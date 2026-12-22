# 本機開發與建置

固定專案：`D:\FF14\ModCoding\AnoMech`。後續與朋友合作的 AnoMech 修改都在這裡進行，工作規則記錄於 `AGENTS.md`。

## 2026-12-02：絕伊甸 P2.5 水晶階段與開場

選單：`Futures Rewritten → P2.5 Ice Veil / 水晶階段 → JP → JP 野團 · Yoruha`。

- JP 野團分工：MT 北、D2 東、ST 南、D1 西；H2 東北、D4 東南、H1 西南、D3 西北。遠程／補師持續向外誘導闇水晶，攻擊順時針的光水晶；光水晶破掉後坦近回中央，遠補留外。
- 中央起步並讀絕對零度；10.9 秒全體、13.2 秒向外擊退 10 碼並冰凍。依使用者 12/02 要求，冰凍縮短為 4 秒，17.2 秒解除、21.1 秒生成光／闇水晶。解除後保留約 3.9 秒可自由移動的空檔，AI 此時才往分工位置走；每次重新開始都回中央。這是縮短等待的練習時間軸，後續事件同步提前 11 秒。
- 25.8 秒中央冰晶開始 Endless Ice Age。水晶生成後約 9 秒開始第一輪扇形讀條、再過 1 秒開始圓範圍。Fast／Normal／Slow 在生成後 15／19／23 秒自動破晶，慢速包含三連地板。這是走位練習，沒有玩家實際傷害、血量或輸出及格判定；中央冰晶亦自動結束。
- 不播放完整過場影片；有實際擊退及冰凍移動／行動限制。冰凍使用資料表 2252 的原生鎖定與冰塊效果，實戰使用的狀態列 ID、擊退速度與次秒級對齊仍未核實，程式保留 UNVERIFIED 註記。
- 最近活人決定誘導目標；R7 圓範圍、20 度長 50 扇形、三次重新取目標位置的 R4 地板。闇扇形碰到其他水晶或中央判失敗；地板殘留並附加致死流血。
- 本機 Action／BNpcBase／EObj 資料確認技能與模型：40255–40259、40262、40121；17827–17830；0x1EA1CB。地板資源 `sgvf_w_btl_b0994.sgb` 內含 `b0994yuka1_o.avfx`。
- 循環起點／間隔由玩家時間軸重建，地板存續到練習結束；不是封包級精確還原。原生畫面、聲音與特效啟動仍須遊戲內確認。

原始玩家參考：[Lily Doll 日野巨集](https://na.finalfantasyxiv.com/lodestone/character/34120564/blog/5500375/)、[Rhoe Leroux P2 時間軸](https://jp.finalfantasyxiv.com/lodestone/character/1916261/blog/5682755/)、[Pansy Forefield 慢破晶處理](https://jp.finalfantasyxiv.com/lodestone/character/27469488/blog/5735601/)。幾何及選目標行為另對照 [BossMod P2AbsoluteZero](https://github.com/awgil/ffxiv_bossmod/blob/master/BossMod.Ultimate/Dawntrail/Ultimate/FRU/P2AbsoluteZero.cs)。

開場另逐段查看 [Nohohon Nohon 實戰影片](https://www.youtube.com/watch?v=cUNLO8MccZc&t=188s)：約 3:13 已被擊退冰凍，3:23 仍冰凍，3:28 已可行動，3:30 尚無光／闇水晶，3:31 水晶出現；時間骨架對照 [BossMod FRUStates.P2AbsoluteZero](https://github.com/awgil/ffxiv_bossmod/blob/master/BossMod.Ultimate/Dawntrail/Ultimate/FRU/FRUStates.cs)。51 項 P2.5 專項測試通過（含八角色、三速度、每組八種子的走位，以及不能移動、解除後就位、過早站外圈被推落場的驗證）；原生遊戲內演出尚待實測。

## P2 Trine：中央三角與波次圖解校正

完整閱讀 [Darin Averin 圖文](https://jp.finalfantasyxiv.com/lodestone/character/42011606/blog/5686019/) 的本文及 14 張圖片。外圈六個三角座標與原程式相符；舊版漏了中央朝右的配置，且其中一個首波組合不是三個相鄰三角。

- 外圈維持 60 度旋轉對稱、每個正三角形邊長 10 碼。中央可設定隨機／朝左／朝右，固定第三波出現；預兆 EObj 與傷害頂點使用同一個三角形資料。
- 朝右中央的三個爆心為 `(5.7735,0)`、`(-2.8868,5)`、`(-2.8868,-5)`，朝左將 X 反號。每個爆心各是一個半徑 6 碼的圓，不是以場中央畫單一大圓。本機 Action 47840 是 CastType 2、EffectRange 6，不額外加施法者半徑。
- 設定外圈由西北順時針編為 1–6；枚舉首波三個相鄰、第二波一個、第三波中央加外圈兩相鄰的 12 種排列，乘上兩種中央朝向共 24 圖案。文章 Chapter 3 明列這是實裝前假設，這些排列是依其規則展開的練習集合，不能當成已確認實戰全部隨機組合。
- 跑位按原 [Yan 攻略](https://yan-flash.com/ultimate/yosei-ranbu#ult-phase-2) 現行優先：坦克由西北逆時針找第一個首波三角，補師／DPS 由正北順時針找第一個；MT 在合法安地靠近王、ST 最外圈。維持先躲半場刀再進已爆區的節奏。
- 邊界測試分別驗證中央兩種朝向，距離頂點小於 6 碼命中、大於 6 碼不命中；另比對實際傷害查詢的三個爆心與預兆物件朝向。原生遊戲內畫面及動畫同步仍須實測。
- 後續收到遊戲截圖指出中央預兆與爆炸仍有偏移。原先測試只比對公式與物件 ID，不能證明原生 VFX 可見尖端的位置正確。現已改成逐個存活預兆物件取得位置、旋轉及 EObj ID，再將三個頂點同時作為傷害原點與原生 ActionEffect 的明確目標位置；預兆不存在時不再產生獨立爆炸。新增平移與旋轉物件測試。這是綁定資料的修正，尚未完成截圖所指出之原生畫面偏移的實機驗證，不能標記為已解決。
- 第二次截圖回報後，讀取實機 `2AAB41` 日誌，確認中央 EObj 在 `(100,0,100)`，爆點仍為公式頂點，並非使用錯誤 DLL。發現前版讀取的是 GameObject 變換，沒有讀 SharedGroup 的繪圖變換；現在由原生 SharedGroup 的平移、四元數及縮放構成矩陣，轉回場地座標後同時供爆點、原生 ActionEffect 及 AI 使用。AI 改在移動當刻讀取已載入模型。繪圖模型未載入時記錄警告且不產生不可見傷害。`[Trine.Geometry]` 會記錄物件位置、角度、完整繪圖矩陣及三個爆心，供下次實機運行確認差異。模型與物件變換不同的兩個測試先失敗再通過，另有中央模型轉 180 度後的實際命中／不命中案例。尚未取得這次更新後的原生繪圖矩陣，不能宣稱已證明截圖偏移的根因或完成實機修正。

頂點與物件 ID 另對照 [BossMod P2Trines](https://github.com/awgil/ffxiv_bossmod/blob/master/BossMod.Ultimate/Dawntrail/Ultimate/UMAD/P2Trines.cs) 與 [Splatoon P2_Trine_Beta](https://github.com/PunishXIV/Splatoon/blob/main/SplatoonScripts/Duties/Dawntrail/Dancing%20Mad/P2_Trine_Beta.cs)。

## 已合併的自訂內容

從 `D:\FF14\Mods\AnoMechMine` 移植 10 個既有檔案的差異及 16 個新增程式／測試／攻略檔案。兩份專案基底均為 `1646a7068c2071a3d1fd9e3c84550dfd3f1b6ade`，移植後逐檔核對內容一致，未覆蓋其他核心檔案。

- `(custom)` 名稱與 Yoruha 製作人。
- 可切換的 BGM 設定、P1 Yoruha TP 跑法。
- P2 Trine 地板預兆、左右翼及攻略。
- P3 完整第一次決戰、TLB3、麻將預兆與 Limit Cut 銜接。
- 兩王先拉到中央、第一組 MT 無敵兩連、第二組 MT → ST。
- 對應測試與歷史攻略／設計記錄；第三組雷與 Black Hole 不另改動。

## 建置命令

### P3 後半 Black Hole / JP Yoruha

Implosion 地面扇形提示：47869／47870／47871 均無一般 Omen。模型 5010 的 m0295、AnimationVariant 2 的 PAP 引用垂直 `m0295cbbm_sp_e_2lp_c0i.avfx`／水平 `m0295cbbm_sp_g_2lp_c0i.avfx`。0.5.1.2 只補播施法循環，不能證明地板光有顯示；此做法已撤回。現在直接以原生 Static VFX 在施法快照的場地位置及 Y 軸旋轉播放相應資源，脫離角色動畫狀態；水平在起手 30 frames 後、垂直在 40 frames 後出現（113.38 起讀、114.38／114.72 顯示），118.38 技能釋放時清除。時間取自遊戲 TMB 起手長度，影片有解說暫停／慢放，不能把影片秒數直接當遊戲秒數。傷害仍在 119.09／121.11 分兩軸結算。本機確認原生資源與材質存在；方向、時間、清除及多人同步有無介面測試，實機亮度、形狀與自然淡出仍未驗證。

原生 VFX 建立使用 SDK `VfxObject.Create`，Run／Remove 入口對照 [VFXEditor](https://github.com/0ceal0t/Dalamud-VFXEditor/blob/main/VFXEditor/Interop/ResourceLoader.Vfx.cs)。只追蹤本插件自己建立的物件；引擎提前移除時清空持有指標，停止／重開／卸載時清理，避免重複移除。多人封包傳播同一資源、世界座標、旋轉與清除；接收端只接受這兩個已確認資源。日誌 `[GroundVfx] Created` 可確認原生建立成功。

新增 JP → Yoruha，原有兩種線優先保留在 Original。標記改按攻略網站的各自按 macro：第一組隨機攻擊1–3、第二組隨機綁1–3、第三組隨機止1–2，不設職業或汚泥優先；頭上標記與 AI 接線使用同一份每局排列，並由房主同步給隊友。依 Yan 後半攻略及タワー影片逐項核對左右二選一、兩段 Implosion、24 發線的持有人及四次交換；首線反時針，其後順時針。第一波第二組依上一個黑洞的實際距離分線，避免王方向旋轉後固定索引接錯。補師汚泥先解除、DPS 後解除；兩次 Edict 各自抽目標；分組與拉王改為カオス ST/H2/D1/D2、エクスデス MT/H1/D3/D4。Release 設定可指定三次ビンタ、Implosion、地団駄先頭割組與位置分支。黑洞每一組サンダガ固定 MT 第一下、ST 第二下；單次不要求減傷，連續兩次且沒有無敵才失敗。黑洞使用獨立傷害規則，未改第一次決戰與 Limit Cut 的減傷判定。

逐波持線表、來源差異、實測步驟及未實作的補血判定，見 [P3 Black Hole 分析](P3_BlackHole_Yoruha_JP_攻略與驗證.md)。本次不再修改 P2；無介面測試不代表原生遊戲畫面已驗證。

在專案根目錄執行：

```powershell
.\tools\Rebuild-Custom.ps1
```

預設先跑完整插件測試，再 Release Rebuild。需要針對自訂機制驗證時：

```powershell
.\tools\Rebuild-Custom.ps1 -TestFilter 'FullyQualifiedName~UmadP1HinoTests|FullyQualifiedName~UmadP2TrineTests|FullyQualifiedName~UmadP3FirstDecisiveBattleTests|FullyQualifiedName~LimitCut'
```

同一份程式已完成適當測試時，重建可使用 `-SkipTests`；`build-info.json` 會如實標示略過測試。

固定輸出：

- `D:\FF14\Mods\AnoMesh\AnoMech.dll`
- `D:\FF14\Mods\AnoMesh\AnoMech-custom-Yoruha.zip`

每次成功建置都取代上次輸出，刪除舊產物及短暫的 `.previous`，不新增日期備份或其他 mod 副本。測試／編譯失敗則保留上一份成功發布的套件。清理不包含原始碼、Git、遊戲設定、其他模組或朋友的開發目錄。

## 本次驗證與載入

2026-11-24：68 個自訂機制與 Limit Cut 專項通過。Release Rebuild 成功，保留既有 `UltimateSuppressionScenario.cs:403` 的 CS8602 警告。第二次以相同來源 Rebuild 驗證替換流程：舊檔測試標記已刪除，artifacts 只剩固定目錄及 ZIP，沒有暫存備份殘留；兩次 DLL SHA256 一致。

本次未重跑全部場景回歸，也未重新驗證遊戲內畫面／聲音／多人。

目前 Dalamud 設定仍指向另一份 `D:\FF14\Mods\Duty-combat-test\AnoMech.dll`，其中含朋友的 FRU 預覽檔案，因此沒有擅自覆蓋該版本。要載入本專案的合併版，請在 Dalamud 開發插件設定改選固定輸出的 `D:\FF14\Mods\AnoMesh\AnoMech.dll`；本次未直接修改運行中的遊戲設定。

發布位置已依使用者最新要求固定為 `D:\FF14\Mods\AnoMesh`；原始碼與開發仍固定在 `D:\FF14\ModCoding\AnoMech`。每次成功 Rebuild 替換這個資料夾內的舊產物。
