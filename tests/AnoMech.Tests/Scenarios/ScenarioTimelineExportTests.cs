using System.Collections;
using System.Globalization;
using System.Reflection;
using AnoMech.Core.Game;
using AnoMech.Core.Game.Party;
using AnoMech.Core.Scenarios;
using AnoMech.Core.Scenarios.Rolls;

namespace AnoMech.Tests;

// Runs one scenario headless and writes what it sent to the client as a replay-timeline-shaped CSV,
// for .claude/tools/replay_verify_scenario.py to diff against a replay. Parameters:
//   Scenario   full type name
//   Out        CSV path
//   Strat, Seed
//   Overrides  "Name=value|Name=value" (`dotnet test` eats `;`). Values: a static member of the type (Direction=E), an
//              enum name, a number or bool, or a comma list or tuple of those. A list element that is itself a list goes
//              in brackets (ConeTargets=[MainTank],[OffTank,CasterDps,MeleeDpsA],null); a dictionary is Key:value pairs
//              (Debuffs=MainTank:LongSupport,OffTank:ShortSupport).
//              A scenario on rolls pins them by the roll's field name: Roll=value for a fight-wide roll (Kick=Axe,
//              ArmRotations=Clockwise,Clockwise,...), Roll.Role=card for a player's card or setting
//              (Tethers.MainTank=CloseInner, Tethers.OffTank=CloseInner#1 for the second copy, Doom.RegenHealer=Yes,
//              Doom.MainTank=none, BeyondDefence.MainTank=Force). Any other scenario: properties of its SettingsOverrides,
//              a dotted path reaching into a nested object.
public class ScenarioTimelineExportTests
{
    [Explicit]
    [Test]
    public void ExportTimeline()
    {
        var name = TestContext.Parameters.Get("Scenario");
        var scenarioType = name is null ? null : typeof(Game).Assembly.GetType(name);
        Assert.That(scenarioType, Is.Not.Null, $"Scenario parameter '{name}' is not a scenario type's full name.");
        var output = TestContext.Parameters.Get("Out");
        Assert.That(output, Is.Not.Null.And.Not.Empty, "Out parameter (CSV path) is required.");
        var overrides = TestContext.Parameters.Get("Overrides") ?? "";

        var run = ScenarioRun.Execute(scenarioType!, TestContext.Parameters.Get("Strat", 0), TestContext.Parameters.Get("Seed", 0),
            new ScenarioRunOptions
            {
                TimelinePath = output,
                // The replay has the BGM; the sim sends it only with scenario BGM on.
                Configure = config => config.SuppressBgm = false,
                Overrides = overrides.Length == 0 ? null : target => Apply(scenarioType!, target, overrides),
            });
        TestContext.Out.WriteLine(run.ToString());
        Assert.That(run.Failure, Is.Null, run.ToString);
    }

    private static void Apply(Type scenarioType, object target, string assignments)
    {
        if (target is RollPins pins)
        {
            var definition = scenarioType.GetInterfaces()
                                         .Single(i => i.IsGenericType && i.GetGenericTypeDefinition() == typeof(IScenario<>))
                                         .GetGenericArguments()[0];
            foreach (var (path, text) in Assignments(assignments))
                PinRoll(pins, definition, path, text);
            return;
        }

        const BindingFlags flags = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;
        foreach (var (path, text) in Assignments(assignments))
        {
            // A dotted path reaches into a nested object, e.g. a PerRoleSetting's Seats.
            var owner = target;
            var members = path.Split('.');
            foreach (var member in members[..^1])
                owner = Property(owner, member).GetValue(owner)
                        ?? throw new ArgumentException($"{path}: {member} is null.");
            var property = Property(owner, members[^1]);
            var value = Parse(property.PropertyType, text);
            // A get-only array (EndAttacks { get; } = new EndAttack?[4]) is filled in place.
            if (!property.CanWrite && property.GetValue(owner) is Array existing && value is Array items)
                Array.Copy(items, existing, Math.Min(items.Length, existing.Length));
            else
                property.SetValue(owner, value);
        }

        static PropertyInfo Property(object owner, string member)
            => owner.GetType().GetProperty(member, flags)
               ?? throw new ArgumentException($"{owner.GetType().Name} has no property {member}.");
    }

    private static IEnumerable<(string Path, string Text)> Assignments(string assignments)
        => assignments.Split('|', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
                      .Select(a => (a[..a.IndexOf('=')].Trim(), a[(a.IndexOf('=') + 1)..].Trim()));

    private static void PinRoll(RollPins pins, Type definition, string path, string text)
    {
        var names = path.Split('.');
        var roll = definition.GetField(names[0], BindingFlags.Public | BindingFlags.Static)?.GetValue(null)
                   ?? throw new ArgumentException($"{definition.Name} has no roll {names[0]}.");
        var rollType = roll.GetType();
        if (names.Length == 1)
        {
            var valueType = RollValueType(rollType);
            CallPin(nameof(RollPins.Pin), typeof(Roll<>), valueType, pins, roll, Parse(valueType, text));
            return;
        }

        var role = Enum.Parse<PartyRole>(names[1], ignoreCase: true);
        var cardType = rollType.GetGenericArguments()[0];
        if (rollType.GetGenericTypeDefinition() == typeof(PlayerSetting<>))
        {
            CallPin(nameof(RollPins.Pin), typeof(PlayerSetting<>), cardType, pins, roll, role, Parse(cardType, text));
            return;
        }
        if (text.Equals("none", StringComparison.OrdinalIgnoreCase))
        {
            CallPin(nameof(RollPins.PinNoCard), typeof(Assignment<>), cardType, pins, roll, role);
            return;
        }
        var hash = text.IndexOf('#');
        if (hash < 0)
            CallPin(nameof(RollPins.Pin), typeof(Assignment<>), cardType, pins, roll, role, Parse(cardType, text));
        else
            CallPin(nameof(RollPins.Pin), typeof(Assignment<>), cardType, pins, roll, role, Parse(cardType, text[..hash]),
                    int.Parse(text[(hash + 1)..], CultureInfo.InvariantCulture));
    }

    // The T of the Roll<T> a roll derives from.
    private static Type RollValueType(Type rollType)
    {
        for (var type = rollType; type is not null; type = type.BaseType)
            if (type.IsGenericType && type.GetGenericTypeDefinition() == typeof(Roll<>))
                return type.GetGenericArguments()[0];
        throw new ArgumentException($"{rollType.Name} is not a roll.");
    }

    // RollPins' generic overload whose first parameter is `rollKind`, taking the given arguments.
    private static void CallPin(string name, Type rollKind, Type typeArgument, RollPins pins, params object?[] arguments)
    {
        var method = typeof(RollPins).GetMethods()
                                     .Single(m => m.Name == name && m.IsGenericMethodDefinition
                                                  && m.GetParameters().Length == arguments.Length
                                                  && m.GetParameters()[0].ParameterType.GetGenericTypeDefinition() == rollKind);
        method.MakeGenericMethod(typeArgument).Invoke(pins, arguments);
    }

    private static object? Parse(Type type, string text)
    {
        type = Nullable.GetUnderlyingType(type) ?? type;
        if (text == "null") return null;
        if (text.StartsWith('[') && text.EndsWith(']')) text = text[1..^1];
        if (type.IsGenericType && type.FullName!.StartsWith("System.ValueTuple`"))
        {
            var fields = type.GetGenericArguments();
            var parts = SplitTopLevel(text);
            if (parts.Count != fields.Length) throw new ArgumentException($"{text}: expected {fields.Length} values.");
            return Activator.CreateInstance(type, fields.Select((f, i) => Parse(f, parts[i])).ToArray());
        }
        if (DictionaryTypes(type) is var (keyType, valueType))
        {
            var dictionary = (IDictionary)Activator.CreateInstance(typeof(Dictionary<,>).MakeGenericType(keyType, valueType))!;
            foreach (var pair in SplitTopLevel(text))
            {
                var colon = pair.IndexOf(':');
                if (colon < 0) throw new ArgumentException($"{pair}: expected Key:value.");
                dictionary[Parse(keyType, pair[..colon].Trim())!] = Parse(valueType, pair[(colon + 1)..].Trim());
            }
            return dictionary;
        }
        if (type != typeof(string) && ElementType(type) is { } element)
        {
            var items = SplitTopLevel(text).Select(t => Parse(element, t)).ToArray();
            var array = Array.CreateInstance(element, items.Length);
            for (var i = 0; i < items.Length; i++) array.SetValue(items[i], i);
            return type.IsArray || type.IsInterface ? array : Activator.CreateInstance(type, array);
        }
        if (type.IsEnum) return Enum.Parse(type, text, ignoreCase: true);
        if (type == typeof(string)) return text;
        const BindingFlags statics = BindingFlags.Static | BindingFlags.Public;
        if (type.GetField(text, statics) is { } field && field.FieldType == type) return field.GetValue(null);
        if (type.GetProperty(text, statics) is { } property && property.PropertyType == type) return property.GetValue(null);
        if (type.GetConstructor([typeof(float)]) is { } fromFloat)
            return fromFloat.Invoke([float.Parse(text, CultureInfo.InvariantCulture)]);
        return Convert.ChangeType(text, type, CultureInfo.InvariantCulture);
    }

    // Commas inside brackets belong to a nested list.
    private static List<string> SplitTopLevel(string text)
    {
        var parts = new List<string>();
        var (depth, start) = (0, 0);
        for (var i = 0; i < text.Length; i++)
        {
            if (text[i] == '[') depth++;
            else if (text[i] == ']') depth--;
            else if (text[i] == ',' && depth == 0)
            {
                parts.Add(text[start..i].Trim());
                start = i + 1;
            }
        }
        parts.Add(text[start..].Trim());
        return parts;
    }

    private static (Type Key, Type Value)? DictionaryTypes(Type type)
    {
        if (!type.IsGenericType) return null;
        var definition = type.GetGenericTypeDefinition();
        if (definition != typeof(IReadOnlyDictionary<,>) && definition != typeof(IDictionary<,>) && definition != typeof(Dictionary<,>))
            return null;
        var arguments = type.GetGenericArguments();
        return (arguments[0], arguments[1]);
    }

    private static Type? ElementType(Type type)
        => type.IsArray
            ? type.GetElementType()
            : type.IsGenericType && typeof(IEnumerable).IsAssignableFrom(type)
                ? type.GetGenericArguments()[0]
                : null;
}
