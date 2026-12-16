# ゲーム詳細仕様書（仮タイトル：クリスマスの一夜）

- **作成日**：2026/12/16
- **対象イベント**：Sinfonia GameJam 2026 Winter（企画書提出：12/16 15:30 / 講評：12/16 20:30 / ビルド提出締切：12/18 20:30）
- **チーム**：TeamE（4人）
- **リポジトリ**：
  - 本体：`https://github.com/HIBIKI5201/SinfoniaGameJam2026_TeamE`
  - 外部無料アセット用サブモジュール：`https://github.com/HIBIKI5201/SinfoniaGameJam2026_TeamE_AssetStoreTools`（配置先：`Assets/AssetStoreTools/`）
- **開発環境**：Unity 6000.3.28f1 / URP / Input System / Cinemachine 3 / DOTween (HOTween v2) / Symphony Framework v7.2.0 / Windows（exe）ビルド

---

## 1. プロジェクト概要

| 項目 | 内容 |
| --- | --- |
| テーマ（ジャンル） | 3D スクロールシューティング |
| タイトル | **未定（TBD）** ※イメージ：クリスマスの一夜 |
| コンセプト | **フィーバー時の圧倒的疾走感と快感がある、ハイスコアを目指すタイムアタック** |
| ゲームループ | 制限時間内に家々へ正しくプレゼントを届け、ハイスコア（ランキング上位）を狙うスコアアタック |
| 操作デバイス | **マウスのみ**（左クリック・右クリック・ホイール） |
| 視点・進行 | 斜め約30度下を見下ろす 3D カメラ / 手前から奥への自動直進スクロール |

---

## 2. 操作仕様

入力は **Unity Input System** を使用する（旧 `UnityEngine.Input` は使用禁止）。  
既設の `Assets/Settings/InputSystem_Actions.inputactions` へ操作 Action（`ThrowPresent` / `ThrowSleepMagic` / `SwitchColor` / `AimPosition`）を定義し、`Mouse.current` の `Update()` ポーリングではなく **イベント駆動（`performed` コールバック）** で受け取る。

| 操作 | アクション | 備考 |
| --- | --- | --- |
| マウス移動 | エイム（照準移動） | 画面上のマウス位置から 3D 空間へ Raycast |
| 左クリック | 選択中のプレゼントを投げる | **クリック連打のみ（長押し連射なし）** |
| 右クリック | 睡眠魔法（寝かせて電気を消す）を投げる | 悪い子の家（電気ON）に対して使用 |
| マウスホイール | 投げるプレゼントの色を切り替え | 有効色リストを循環切替（Easy 1色・フィーバー中は無効＆SEなし）。`scroll.y` の符号判定＋短いクールダウン（0.05〜0.1秒）で2色飛びを防止 |

- プレイヤー（サンタのソリ等）は**自動直進のみ**で、移動操作は行わない。
- 障害物・HP 概念はなし。
- プレイ中のポーズ画面は**実装しない**。
- タイトル画面等に **BGM / SE の音量設定** を用意する。

---

## 3. コアメカニクス

### 3.1 狙い方と着弾判定

1. マウスカーソル位置（`AimPosition` Action）から 3D 空間に向けて `Physics.Raycast` を行う。
   - **単一 Raycast 集約**：Raycast は `ThrowController` 1 箇所に集約し、現在ホバー中の家（`IHouseTarget`）をイベント／プロパティで公開して `ReticleUI` から購読する（二重 Raycast しない）。
2. 家の当たり判定にカーソルが乗った状態でクリックすると、投げたプレゼント／睡眠魔法は**その家の煙突へホーミング**して確実に届く。
   - 当たり判定には見た目より一回り大きい `SphereCollider`（家専用レイヤー推奨）を使用し、多少カーソルがズレても気持ちよく当たるようにする。
   - **弾の飛行・再利用**：家はワールド座標で静止しているため、発射位置から煙突（または地面）への放物線移動は **DOTween（`DOJump`）** で実装し、弾の生成・破棄には **`UnityEngine.Pool.ObjectPool<Projectile>`** を使用する（プール返却時・`OnDisable` 時は `DOKill()` 必須）。
   - **素早い「右→左クリック」対策**：悪い子の家へ右クリック（睡眠魔法）直後に左クリック（プレゼント）を連打しても失敗にならないよう、**睡眠魔法の飛行時間をプレゼントより短く設定する**（例：睡眠魔法 `0.12秒` / プレゼント `0.25秒`）。
   - **二重発射ガード**：すでに配達確定弾が向かっている家（`IsPendingDelivery == true` 等）へは、特にフィーバー連打時に余計な二重発射をしないようガードする。
3. 家にカーソルが乗っていない状態でクリックすると、カーソル方向の地面（道端）へ `DOJump` で飛んでいき、着地後そのまま消滅（プール返却）する（空振り）。

### 3.2 家の判別と状態遷移

- **良い子の家**：電気が消えている（すでに寝ている）→ そのまま指定色のプレゼントを投げる。
- **悪い子の家**：電気がついている（まだ起きている）→ 先に右クリックの睡眠魔法で電気を消してから、指定色のプレゼントを投げる。
- **欲しいプレゼントの色**：
  - 基本方針：**家の色とプレゼントの色を対応させる**。
  - **Low Poly アセット対策＆マテリアル複製防止（重要）**：`Christmas Pack FREE` 等のローポリアセットは単一カラーパレットテクスチャ（UV アトラス）を使っていることが多く、単純な色変更だけでは見分けにくい場合があるため、**色付き吹き出しアイコン／屋根上マーカー／カラー枠をすぐ併用できるスロット**を家 Prefab にあらかじめ用意する。また Renderer の色を変える際は `renderer.material.color`（マテリアル複製・メモリリークの原因）を避け、**`MaterialPropertyBlock`** または事前作成マテリアルの **`sharedMaterial` 差し替え**を使用する。
  - 電気がついている（悪い子の）状態でも、**欲しいプレゼントの色は消灯前から視認できる**ようにする。

```mermaid
stateDiagram-v2
    [*] --> Awake : 電気ON（悪い子）
    [*] --> Sleeping : 電気OFF（良い子）

    Awake --> Sleeping : 右クリック（睡眠魔法）
    Awake --> Failed : 左クリック（通常プレゼント）
    Awake --> Delivered : 左クリック（フィーバー中）

    Sleeping --> Delivered : 左クリック（正解色のプレゼント / フィーバー中）
    Sleeping --> Failed : 左クリック（色違いプレゼント）
    Sleeping --> Sleeping : 右クリック（何も起きない）

    Delivered --> Delivered : 再クリック（何も起きない）
    Failed --> Failed : 再クリック（何も起きない）
```

| 現在の状態 | 投げたもの | 結果 | 演出・処理 |
| --- | --- | --- | --- |
| `Awake`（電気ON） | 睡眠魔法（右） | `Sleeping` に遷移 | 消灯演出・魔法エフェクト・SE |
| `Awake`（電気ON） | 通常プレゼント（左） | **`Failed`（配達不可）** | 減点・フィーバーゲージ減少・失敗ビジュアル＆SE |
| `Sleeping`（電気OFF） | 正解色プレゼント（左） | **`Delivered`（配達済）** | 加点・フィーバーゲージ増加・星のパーティクル＆SE |
| `Sleeping`（電気OFF） | 色違いプレゼント（左） | **`Failed`（配達不可）** | 減点・フィーバーゲージ減少・失敗ビジュアル＆SE |
| `Sleeping`（電気OFF） | 睡眠魔法（右） | 変化なし | 何も起きない |
| `Awake` / `Sleeping` | フィーバー中プレゼント（左） | **`Delivered`（配達済）** | 電気・色に関係なく一撃で配達成功（星のパーティクル＆SE） |
| `Delivered` / `Failed` | どちらでも | 変化なし | 何も起きない（やり直し不可） |

- 通常モード（Easy / Normal / Hard）で、配達せず手前に通り過ぎた家に対してペナルティはなし。

### 3.3 家の種類とステージ生成

- 画面の**横幅全体にランダム複数列**で家を配置しながら、手前から奥へスクロールさせる。
- 家の種類（モデル・サイズ等）を複数用意し、**種類ごとに得点を変える**。
- 通り過ぎた家は **`UnityEngine.Pool.ObjectPool<HouseTarget>`** で再利用（返却時に `DOKill()` ＆状態・Transform リセット）し、背景チャンクは順送りワープで再利用して制限時間中（エンドレス時は無限）途切れず生成し続ける。

### 3.4 スコア計算

- コンボ倍率は設けず、**純粋な加点（および失敗時の減点）方式**とする。
- スコアの下限は `0` とする（マイナスにはしない）。
- 各数値は後から UX 調整できるよう `ScriptableObject` で管理する（以下は初期仮値）。

| 項目 | 仮数値 | 備考 |
| --- | --- | --- |
| 家の得点（小） | `+100` | アセット確定後に調整 |
| 家の得点（中） | `+200` | アセット確定後に調整 |
| 家の得点（大） | `+300` | アセット確定後に調整 |
| 誤投擲ペナルティ | `-50` | 電気ONへの投擲 / 色違い投擲 |

---

## 4. フィーバーシステム

コンセプトの核となる「圧倒的疾走感と快感」を生み出すシステム。

- **ゲージ上昇**：配達成功（`Delivered`）ごとに上昇。
- **ゲージ減少**：投げ間違え（`Failed`）で一定量減少（下限 `0`）。
- **発動条件**：ゲージ満タンで**自動発動**。
- **フィーバー中のルール**：
  - 睡眠魔法とプレゼントの色分けが**すべて統合**される。
  - 専用のスペシャルプレゼント 1 種類を**左クリック連打**して、どの家（電気ON/OFF・色問わず）にも投げまくって配達できる。
  - フィーバー中に配達した分では次のゲージは溜まらない。
- **フィーバー中の演出**：
  - スクロール速度を**狙ってクリックできる範囲内で上昇**。
  - **Cinemachine 3**：`CinemachineCamera`（1台構成）の `Lens.FieldOfView` を `FeverConfig.FovBonus` 参照＋**DOTween** で滑らかに拡大し、突入時に **`CinemachineImpulse`** でカメラシェイクを再生。
  - **URP `Volume`（ポストプロセス）＋集中線 UI**：フィーバー用 Global `Volume`（Chromatic Aberration / Bloom / Vignette 等）の `weight` と集中線 UI の `CanvasGroup.alpha` を **DOTween** で補間。
  - BGM を通常用から**フィーバー専用 BGM** へ滑らかに切り替え（DOTween `DOFade` または `AudioMixer` Snapshot）。
- **終了条件**：設定された持続時間（調整可能、仮値：`10秒`）の経過で終了し、ゲージは `0` から再スタート。

---

## 5. ゲームモード仕様（全5モード）

| モード | 優先度 | 制限時間 | スクロール速度 | プレゼント色数 | フィーバー | 特徴 |
| --- | --- | --- | --- | --- | --- | --- |
| **チュートリアル** | 高（Phase 2） | なし | 専用（ゆっくり） | 段階的（1→2色） | 体験あり | 専用ステップ制ステージ |
| **イージー** | 最高（Phase 1） | 約60秒 | 遅め | 1色 | あり | 基本体験・スコアアタック |
| **ノーマル** | 高（Phase 2） | 約60秒 | 普通 | 2色 | あり | 色切替ありの標準難易度 |
| **ハード** | 高（Phase 2） | 約60秒 | 速め | 3色 | あり | 高速・3色切替 |
| **エンドレス** | 低（Phase 3 / 余力枠） | 無制限 | ウェーブ毎に無限上昇 | 最大6色 | **なし** | 固定ウェーブ・1ミス即終了・スピードメーター表示 |

### 5.1 チュートリアルモード（専用ステップ制）

イージーのランダム生成に重ねるのではなく、**固定配置のチュートリアル専用進行**として実装する。

1. **Step 1：基本配達** — 電気OFFの家が出現。左クリックでプレゼントを届ける。
2. **Step 2：睡眠魔法** — 電気ONの家が出現。右クリックで消灯してから左クリックで届ける。
3. **Step 3：色切り替え** — 別色の家が出現。マウスホイールで色を切り替えて届ける。
4. **Step 4：フィーバー体験** — フィーバーゲージが溜まって発動。色や電気を気にせず連打で配る快感を体験して完了。

※各ステップは操作ガイド UI（Kenney Input Prompts 等）を表示し、成功するまで進行を緩やかにする／対象の家を再出現させる。進行制御は `Update()` の巨大な `switch` ではなく **Unity 6 `Awaitable` ＋ Symphony `Utility.Awaitable.WaitUntil`** による非同期シーケンスで記述する。

### 5.2 エンドレスモード（時間があれば実装）

- **フィーバーなし**。代わりに **スピードメーター UI** を表示し、速度上昇を視覚的に演出する。
- ウェーブごとに**出現する家の数と指定プレゼントが厳密に決められた固定構成**で生成する。
- ウェーブクリアごとにスクロール速度が上昇（上限なし）し、使用するプレゼント色数も段階的に最大 6 種類まで増やす。
- **ゲームオーバー条件（1つでも発生したら即終了）**：
  1. 違う色のプレゼントを投げた
  2. 電気がついている家にプレゼントを投げた
  3. 1軒でも配り損ねて通り過ぎた
  4. 家の外（道端）へ外して投げた（空振り）

---

## 6. 画面遷移・UI・ランキング・サウンド

### 6.1 画面遷移

```mermaid
flowchart LR
    Title["タイトル画面\n(チーム名必須 / モード選択 / ランキング / 音量設定)"]
    Game["インゲーム画面\n(Easy / Normal / Hard / Tutorial / Endless)"]
    Result["リザルト画面\n(スコア / Top5名前入力 / ランキング表示)"]

    Title -->|モード選択| Game
    Game -->|制限時間終了 / ゲームオーバー / 完了| Result
    Result -->|リトライ| Game
    Result -->|タイトルへ| Title
```

- **シーン構成**：**複数シーン構成**（`TitleScene.unity` / `InGameScene.unity` / `ResultScene.unity`）とし、シーン遷移は Symphony Framework の **`Attacca`**（`using SymphonyFramework.AttaccaModule;`）で行う。
  - 画面ごとに個別に開いて調整でき、チーム内のシーン競合を減らしつつ、リトライ時の状態リセットをクリーンに保つ。
  - シーンを跨ぐ状態（選択中 `GameMode`・直前の結果スコア・シーン遷移）は `GameFlowManager`（`Partitura` に `LifetimeEnum.Persistent` 登録）が管理し、インゲーム中の進行（タイマー・スコア等）は `InGameScene` 内の `GameManager`（`LifetimeEnum.Scene` 登録）が管理する。
  - `SceneLoadConfig` の自動初期シーンロードは OFF とし、`InGameScene` を直接 Play した際もデフォルト設定（Easy 等）で単体テストできるようにする。
- **タイトル画面にはチーム名をはっきり記載すること**（Sinfonia Game Jam 規約で必須）。
- 基準解像度は `1920 x 1080`（`CanvasScaler`: Scale With Screen Size / Match `0.5`）とし、`1280 x 720` 等でも崩れないようにする。

### 6.2 インゲーム HUD

- **残り時間表示**（通常モード：表示秒数の変化時のみイベント更新） / **スピードメーター**（エンドレスモード）
- **現在スコア**（加点・減点時の `ScorePopup` は `ObjectPool` ＋ **DOTween `Sequence`** で演出）
- **フィーバーゲージ**（通常・チュートリアルのみ。フィーバー中の残り時間減少は `Update()` ポーリングせず **DOTween** で `FeverDuration` 秒かけて補間）
- **選択中プレゼントの色 UI**：画面右端に縦並び案（**最終レイアウトは UI 担当に一任**）。切替演出に **DOTween** を活用
- **照準（レティクル）**：`ThrowController` のホバー対象イベントを購読し（二重 Raycast しない）、ホーミング対象に乗ったときに **DOTween** で色やサイズを変化させる
- **集中線 UI**：フィーバー中のみ表示（`CanvasGroup.alpha` を DOTween フェード）

### 6.3 ランキング仕様（優先実装）

- モード別（Easy / Normal / Hard、余力で Endless）に **Top 5 ＋ プレイヤー名** をローカル保存する。
- 保存方式：Symphony Framework v7.2.0 の **`Manuscript`**（`using SymphonyFramework.ManuscriptModule;`）を使用する（ランキングおよび BGM / SE 音量設定のローカル保存を統一）。
  - モード別ランキングを `Dictionary<GameMode, List<RankingEntry>>` で保持する場合は、`Project Settings > SymphonyFramework > Manuscript` のローダーを既定の `JsonUtilityLoaderStrategy` から **`NewtonsoftLoaderStrategy`** へ切り替える（順位ソート・Top 5 抽出には **C# LINQ** を活用）。
- **名前入力フロー**：
  - リザルト画面遷移時にスコアが対象モードの **Top 5 圏内** であれば名前入力欄を表示（例：最大10文字、未入力時は `SANTA` 等のデフォルト名）。
  - 圏外の場合は名前入力をスキップしてランキング表示のみ行う。
- タイトル画面からもモード別ランキングを閲覧可能にする。

### 6.4 サウンド仕様

Symphony Framework v7.2.0 の **`Sonority`**（`using SymphonyFramework.SonorityModule;`）とテンプレート既設の `Assets/Settings/AudioMixer.mixer`（`AudioGroupTypeEnum`：`Master` / `BGM` / `SE`）を活用する。
※ 自動生成の `AudioGroupTypeEnum` はグローバル名前空間にあるため、`using SymphonyFramework.Enum;` は書かない。

- BGM / SE 音量設定 UI（タイトル画面等）は `Sonority.SetVolume(nameof(AudioGroupTypeEnum.BGM), volume)` / `SE` と連動させ、設定値をローカル保存する。
- **連打 SE の Unity 6 `AudioRandomContainer` 活用**：
  - `AudioManager` 内に SE 再生用 `AudioSource` を複数本（8〜12 本のリング配列または `ObjectPool<AudioSource>`）用意し、すべての `outputAudioMixerGroup` へ `Sonority.GetSource(nameof(AudioGroupTypeEnum.SE)).outputAudioMixerGroup` を設定する（`Sonority.SetVolume("SE", ...)` がそのまま効く）。
  - 再生 API は Unity 6 の共通基底型 **`AudioResource`**（`using UnityEngine.Audio;`）を受け取る形に統一し、連打 SE（投擲音・配達成功音等）は **`AudioRandomContainer`**（複数クリップ＋ピッチ/音量ランダム揺らぎをノーコード設定）、単発 SE は `AudioClip` を同じメソッドで再生する。
- **BGM 切替**：通常 ↔ フィーバー等の切替には **DOTween `DOFade`** または **`AudioMixer` Snapshot（`TransitionTo`）** で滑らかにフェードする。

#### BGM（4種類）
1. タイトル BGM
2. 通常プレイ BGM
3. フィーバー BGM
4. リザルト BGM

#### SE（つけられるタイミングすべてに配置）
- プレゼント投擲音 / フィーバー時投擲音
- 睡眠魔法の詠唱・着弾音（消灯音）
- プレゼント色切り替え音（ホイール）
- 配達成功チャイム（ジングル等）
- 配達失敗ブザー（電気ON投擲・色違い）
- 空振り（道端落下）音
- フィーバー突入ジングル / 終了音
- 残り時間カウントダウン音（残り5秒・10秒等） / タイムアップ音
- UI カーソル移動音 / 決定音 / リザルト表示音 / ランキング更新音

---

## 7. 技術・データ設計（調整しやすい構成）

### 7.1 共通基盤・Symphony Framework 運用方針
- **有効モジュール（`Assets/Resources/SymphonyFramework/FeatureConfig.asset` で設定済み）**：
  - **ON**：`Partitura`（サービス管理・連携）、`Attacca`（シーン遷移）、`Sonority`（BGM / SE・音量管理）、`Manuscript`（セーブデータ管理）、`Debug HUD`（開発時デバッグ表示）、`Auto Enum Generator`（`SceneListEnum` 等の自動生成）
  - **OFF**：`Fermata`（ポーズなしのため未使用）、`Suite`、`Build Validation`
- **クラス間連携**：Symphony Framework v7.2.0 正式 API **`Partitura`**（`using SymphonyFramework.PartituraModule;`）に統一する（シングルトン `Instance` や `[Obsolete]` の旧 `ServiceLocator` は使わない）。
  - 永続サービス（シーンを跨ぐ `IGameFlowManager` / `IAudioManager` 等）：`Partitura.Register<IGameFlowManager>(this, LifetimeEnum.Persistent);`
  - シーン内サービス（`InGameScene` 内の `IGameManager` / `IFeverController` 等）：`OnEnable()` で `Partitura.Register<IGameManager>(this, LifetimeEnum.Scene);`、`OnDisable()` で `Partitura.Unregister<IGameManager>(this);`
  - 取得側：`PartituraReference<T>`（フィールドキャッシュ＋破棄時の自動再取得）を基本とし、単発参照には `Partitura.TryGet<T>(out var ...)` や `Partitura.WhenRegistered<T>(...)` を使う（毎フレーム `TryGet` を呼ばない）。
- **シーン遷移**：`Attacca.LoadAsync(nameof(SceneListEnum.InGameScene), mode: LoadSceneMode.Single, ...)` を使用し、Build Settings 登録後に自動生成される `SceneListEnum` を参照する（同一シーンのリロード時は Unity 6 の `await SceneManager.LoadSceneAsync(...)` を使用）。
- **Unity 機能・外部ライブラリ活用方針（自前スクリプトを減らすルール）**：
  - **カメラ追従＆演出**：**Cinemachine 3**（`CinemachineBrain` + `CinemachineCamera` 1 台 + `CinemachineFollow`）で追従スクリプトを **0 行** にする（旧 `FollowCameraController` は削除）。フィーバー FOV は `FeverConfig.FovBonus` 参照＋**DOTween**、画面揺れは **`CinemachineImpulse`** を使用。
  - **アニメーション使い分け（ハイブリッド）**：
    - **定型ループ（サンタの浮遊揺れ）**：Unity 標準の **`Animator`（AnimationClip）** に任せ、スクリプトの `Mathf.Sin` 計算を削除。
    - **動的補間・単発リアクション・UI 演出**：**DOTween (HOTween v2)** に統一（弾の `DOJump`、家の `DOPunchScale`/`DOShakeRotation`、`ScorePopup` の `Sequence`、レティクル、FOV・集中線・URP Volume・BGM フェード）。Symphony 内蔵の `Utility.Tween` とは混在させず、破棄／プール返却時の安全策として **`.SetLink(gameObject)` と `DOKill()`** を徹底する。
  - **オブジェクト再利用**：弾・家・ScorePopup に **`UnityEngine.Pool.ObjectPool<T>`** を統一採用。
  - **VFX 自動終了**：パーティクルは **`ParticleSystem` の `Stop Action`**（`Destroy` または `Callback` → `OnParticleSystemStopped` でプール返却）を使い、消滅タイマースクリプトを書かない。
  - **ポストプロセス**：フィーバー疾走感・失敗時赤フラッシュ（赤 Vignette）に **URP Global `Volume`** を活用。
  - **非同期処理**：旧来の `Coroutine` ではなく **Unity 6 標準 `Awaitable`**（`WaitForSecondsAsync` 等、`destroyCancellationToken` 渡し）＋ Symphony `Utility.Awaitable`（`WaitUntil` 等）を使用。
  - **デバッグ・バランス調整**：有効化済みの **Symphony `Debug HUD`** をテストプレイ時のリアルタイム確認に活用。
- **フォルダ構成**：
  - `Assets/Scripts/{Core,Player,Stage,Combat,UI,Audio,Data}/`（`Assets/Scripts/SymphonyFramework/` 配下は自動生成のため編集禁止）
  - `Assets/Prefabs/{Player,Stage,Projectiles,Houses,VFX,UI,Audio}/`
  - 本番シーン：`Assets/Scenes/TitleScene.unity` / `InGameScene.unity` / `ResultScene.unity`
  - 作業用シーン：`Assets/Scenes/Work_Move.unity` / `Work_Throw.unity` / `Work_UI.unity`（または各メンバー作業フォルダ配下）
- **レイヤー設定**：`Target`（家の当たり判定用）、`Ground`（地面・背景用）を追加。

### 7.2 調整用データ構造（ScriptableObject）
一年次でも読んで説明できるシンプルさを保ちつつ、数値をコードに直書きせず `ScriptableObject` で管理する。

- **`PresentColor`（enum）**：`Red`, `Blue`, `Green`, `Yellow`, `Purple`, `White`（仮の最大6色）
- **`GameMode`（enum）**：`Tutorial`, `Easy`, `Normal`, `Hard`, `Endless`
- **`HouseState`（enum）**：`Awake`, `Sleeping`, `Delivered`, `Failed`
- **`ThrowActionType`（enum）**：`Present`, `SleepMagic`, `FeverPresent`
- **`DifficultyConfig`（ScriptableObject）**：
  - モード名、制限時間、基本スクロール速度、使用可能な `PresentColor[]`、家の生成間隔、電気ON（悪い子）の出現率
- **`FeverConfig`（ScriptableObject）**：
  - 発動に必要な配達数、誤投擲時のゲージ減少量、持続時間、フィーバー時速度倍率、カメラ FOV 増加量
- **`HouseData`（ScriptableObject）**：
  - 家の Prefab、基本得点、失敗時減点
- **`EndlessWaveData`（ScriptableObject / Phase 3）**：
  - ウェーブ番号、速度、配置する家と指定色の固定リスト

### 7.3 コーディング規約
チーム全員（一年次）が読んで説明でき、連携しやすいコードに揃えるためのルール。

- **namespace（名前空間）**：**使用しない**（グローバル名前空間に配置する。クラス名が他ロールと重複しないよう役割の分かる名前にする）。
- **Assembly Definition（`.asmdef`）**：独自には作成せず、標準の `Assembly-CSharp` のままにする（既存の `Assets/Scripts/SymphonyFramework/SymphonyFramework.Enum.asmdef` は編集しない）。
- **命名規則**：
  - `private` フィールド：`_camelCase`（例：`_timeLimit`, `_currentScore`）
  - クラス・プロパティ・メソッド・Enum 値：`PascalCase`（例：`GameManager`, `TimeLimit`, `ReportDeliverySuccess`）
  - Interface：先頭 `I` ＋ `PascalCase`（例：`IGameManager`, `IFeverController`）
  - イベント（`event Action`）：`On〜`（例：`OnScoreChanged`, `OnFeverChanged`）
- **Inspector 公開の書き方**：
  - `public` フィールドは使わず、`[SerializeField] private` フィールド ＋ 読み取り専用プロパティ（例：`public float TimeLimit => _timeLimit;`）で公開し、他クラスからの意図しない書き換えを防ぐ。
- **コメント方針**：
  - 公開クラス・Interface・メソッド・イベントには日本語の XML コメント（`/// <summary>...</summary>`）を書き、他の担当者が補完画面だけで役割を確認できるようにする。
- **イベント購読の解除**：
  - `OnEnable()` 等で購読したイベントは、`OnDisable()`（または `OnDestroy()`）で必ず購読解除する。

---

## 8. アセット・素材方針

- **ルール**：常設無料であれば Unity Asset Store 以外も使用可能（期間限定無料・クーポン無料・AI 生成素材は禁止）。
- 外部無料アセットは既存サブモジュール **`Assets/AssetStoreTools/`**（`HIBIKI5201/SinfoniaGameJam2026_TeamE_AssetStoreTools`）配下へ配置する。
  - 追加時はサブモジュール側でコミット＆プッシュしたのち、本体リポジトリ側で参照更新をコミット＆プッシュする（取り込むメンバーは本体プル後に「サブモジュールの更新」を実行）。

### 確定アセット
1. **Christmas Pack FREE - Low Poly 3D Models Pack（ithappy）**
   - https://assetstore.unity.com/packages/3d/environments/fantasy/christmas-pack-free-low-poly-3d-models-pack-348354
   - 用途：プレゼント（最大6種）、サンタ、雪・ツリー・クリスマス装飾、家パーツ等
2. **Kenney Input Prompts**
   - https://kenney.nl/assets/input-prompts
   - 用途：チュートリアル・操作説明のマウスアイコン（左クリック・右クリック・ホイール）
3. **DOTween (HOTween v2)**（Unity Asset Store・常設無料）
   - 用途：放物線投擲（`DOJump`）、家リアクション、ScorePopup、レティクル、FOV・UI・URP Volume・BGM フェード演出（`Assets/AssetStoreTools/` サブモジュールで共有）

### 各タスクで追加選定するアセット
- 家のバリエーション用 3D モデル（種類ごとの得点差を出しやすいもの）
- BGM 4曲・SE 一式
- パーティクル素材（星、魔法、雪、失敗マーク、集中線画像等）

---

## 9. 実装優先度（12/16 〜 12/18 20:30）

### Phase 0：共通土台（最優先ブロッカー）
- **`[0-2]`（共通 Enum / Interface / ScriptableObject / フォルダ / 作業用シーン）を最優先で最初に `main` へマージ**し、残り3人が全員 Pull してから並列開発に入る。

### Phase 1：MVP（12/16・まず通しで遊べる状態）
- 自動直進スクロール ＋ 家のランダム複数列生成
- マウス左・右クリック（Raycast → 煙突ホーミング / 外れ消滅）
- 家の4状態遷移（電気ON→消灯→配達 / 失敗で配達不可）
- Easy モード（1色・60秒・スコア加減点）の通しプレイ（`TitleScene` → `InGameScene` → `ResultScene`）＆初回 `.exe` ビルド確認

### Phase 2：完成版＆本統合（12/17 〜 12/18朝）
- ホイールによる色切替 ＋ Normal（2色）・Hard（3色）モード
- フィーバーシステム（ゲージ増減・自動発動・全統合連打・加速・FOV・集中線・BGM切替）
- チュートリアルモード（専用ステップ制）
- ランキング機能（モード別 Top 5 ＋ 名前入力 ＋ ローカル保存）
- BGM 4種 / SE 一式 ＋ 音量設定 UI
- 演出磨き込み（星のパーティクル、失敗ビジュアル、照準変化、複数種の家）
- **12/17 夜〜12/18 朝に本統合テスト（α版 `.exe` ビルド確認：`[2-8]`）**を実施し、提出当日の大規模コンフリクトを防止

### Phase 3：ストレッチゴール（時間があれば実装）
- エンドレスモード（固定ウェーブ・最大6色・1ミス終了・スピードメーター）
- 追加の演出強化（スコアポップアップ、リザルト演出、雪パーティクル強化等）

---

## 10. 4人チーム向け モジュール分割 & 担当分担（GitHub Projects Role 準拠）

シーン（`.unity`）・プレハブ（`.prefab`）の同時編集によるコンフリクトを防ぐため、GitHub Projects の 4 ロールに合わせてスクリプト・Prefab・作業用シーンの責任範囲を分離する。

| Role（GitHub Projects） | 主な担当タスク（番号） | 実装内容・成果物（例） | 主な作業シーン |
| --- | --- | --- | --- |
| **コア** | `[0-2]` `[0-6]` `[1-1]` `[1-1改]` `[1-8]` `[2-1]` `[2-1改]` `[2-2]` `[2-8]` `[3-4]` `[4-3]` | 共通基盤（最優先マージ）、DOTween 導入共有、`GameFlowManager` / `GameManager` / `FeverController`（`Awaitable`・`PartituraReference`・`Dictionary` 活用）、難易度バランス調整（`Debug HUD` 活用）、MVP 統合・α版統合＆最終ビルド提出 | `InGameScene.unity`（統合時） |
| **移動・ステージ** | `[1-2]` `[1-2改]` `[1-3]` `[1-3改]` `[2-3]` `[2-4]` `[3-6]` | `SantaController`（自動直進＋浮遊は `Animator` へ移行）、**Cinemachine 3** カメラ追従（旧 `FollowCameraController` 削除）、`FeverCameraEffect`（Cinemachine FOV＋`Impulse`＋URP `Volume`＋集中線）、`StageLoopManager`（無限ループステージ）、Christmas Pack FREE 導入＆ステージ装飾、（余力：`EndlessController`） | `Work_Move.unity` |
| **投擲・NPC** | `[1-4]` `[1-5]` `[1-6]` `[2-5]` `[2-7]` `[3-1]` | `ThrowController`＆`Projectile`（`InputActionAsset` イベント駆動・単一 Raycast 公開・`ObjectPool`・DOTween `DOJump`）、`HouseTarget`（4状態・`MaterialPropertyBlock`・DOTween リアクション）、`HouseSpawner`（`ObjectPool` 横幅複数列）、`TutorialController`（`Awaitable` シーケンス）、`DeliveryFeedbackView`＆`ScorePopup`（`ParticleSystem.StopAction`・URP 赤 Vignette・DOTween `Sequence`） | `Work_Throw.unity` |
| **UI・企画・素材** | `[0-3]` `[0-4]` `[0-5]` `[1-7]` `[3-2]` `[3-3]` `[3-5]` | 企画書作成＆提出、アセット/BGM/SE 選定、`TitleUI` / `InGameHUD` / `ResultUI`（DOTween ゲージ＆演出）、`ReticleUI`（`ThrowController` ホバー購読＋DOTween）＆選択色 UI、`AudioManager`（BGM 4種フェード＋Unity 6 `AudioRandomContainer`＋`Sonority` 音量設定 UI）、`RankingManager`＆`RankingPanelUI`（`Manuscript` `NewtonsoftLoaderStrategy`＋LINQ・モード別 Top 5＋名前入力） | `TitleScene.unity` / `ResultScene.unity` / `Work_UI.unity` |

### 連携をスムーズにするための約束事
- **状態通知は `Partitura` ＋ C# イベント（`event Action<...>`）で繋ぐ**：`GameManager` が `OnScoreChanged` / `OnSelectedColorChanged` / `OnFeverChanged` / `OnDeliveryResult` 等を発火し、UI・カメラ・サウンド側が購読することで疎結合を保つ（`OnDisable()` で必ず購読解除）。
- **作業用シーンと Prefab 分離**：普段の開発は各自の `Work_*.unity` と Prefab で完結させ、本番シーン（`TitleScene` / `InGameScene` / `ResultScene`）や共通プレハブを触るときは必ず Discord で宣言する。
- **数値の仮置きで先に繋ぐ**：ロジック側は仮 Cube / 仮 Prefab で先に通し、後から `Christmas Pack FREE` 等の本番モデル・エフェクトへ差し替える。

---

## 11. 未確定事項（TBD）チェックリスト

- [ ] 正式なゲームタイトルの決定
- [ ] 家の「欲しい色」の最終表現（家の色変更のみ vs 吹き出しアイコン併用）※家アセット選定後に確定
- [ ] 家のバリエーション追加アセット、BGM 4曲、SE 一式の選定
- [ ] 各種バランス数値の最終調整（スクロール速度、制限時間、得点/減点、フィーバー必要数・持続時間、ゲージ減少量）
