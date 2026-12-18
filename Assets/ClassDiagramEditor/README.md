# Class Diagram Editor（Unity Editor拡張）

Unity Editor内でクラス図を作成し、通常のC#コード／Unity向けC#コードを生成するツールです。
外部HTML版クラス図エディタと、バージョン付きJSON形式でクラス図データを共有できます。

- 対象Unityバージョン: **Unity 6000.3以降**
- 依存パッケージ: なし（外部ライブラリ不使用）
- 通信: なし。JSON・コード規約・生成コードの処理はすべてローカルで完結します
- バージョン: 1.1.0（キャンバス上で直接作る・つなぐ・編集するGUI操作を追加した版）

> **動作確認について**
> 本パッケージはUnity 6000.3.26f1同梱RoslynでRuntime（UnityEngine参照なし）／Editorとも実コンパイル確認済みです（エラー0・警告0）。
> 実Editor（6000.3.26f1）のbatchmodeでインポート・コンパイル・MenuItem登録・GUI操作ロジックの自動確認も実施済みです。
> ただし画面上でのマウス操作そのもの（ドラッグの感触など）は未確認です。
> Unity 6000.3以降のAPI（IMGUI / EditorWindow / Handles / AssetDatabase など、廃止・非推奨APIを避けた範囲）で実装していますが、
> 導入後はまずテスト用プロジェクトで、ウィンドウ表示・JSON保存／読み込み・コード出力を確認してください。

## 実現可能性の判断

Unity Editor内でのノードベースUIは実現可能と判断し、以下の方針で実装しました。

- **GraphViewは使わない**: GraphViewは実験的API（`UnityEditor.Experimental.GraphView`）であり、
  バージョン間の互換性リスクが高いため採用しませんでした。
  代わりに、安定したIMGUI（EditorWindow + Handles描画）で独自のノードキャンバスを実装しています。
  クラスのドラッグ移動、パン、ズーム、関係線の描画・選択が可能です。
- **コアの分離**: クラス図モデル、JSONシリアライザ、C#生成、Unity向け生成、コード規約処理は
  `Runtime` アセンブリ（`ClassDiagramEditor.Runtime`、`noEngineReferences: true`）に分離し、
  UnityEngineに依存しません。`Editor` アセンブリはウィンドウ表示とファイル出力に専念します。
  これにより、生成ロジックはUnity外でも再利用・検証できます。
- **JSON共有**: 共通形式（`format: "class-diagram"`, `version: 2`。外部HTML版の書き出し形式）を正としつつ、
  インポータは `classes` / `nodes`、`relationships` / `edges`、`kind` / `type`、
  位置の `x`/`y` または `position` オブジェクト、修飾子リスト、名前による関係の接続先など、
  外部HTML版との形式差異を吸収する寛容な実装にしています。JSONパーサも外部依存なしで自前実装しています。
- **PDF規約**: 外部ライブラリなしで、FlateDecodeストリームとテキスト描画演算子（Tj/TJ）から
  テキスト抽出を試みます。スキャン形式PDFや特殊なフォントエンコーディングのPDFでは抽出できない場合があり、
  その場合はOCRが必要である旨をダイアログで通知します（外部サービスへのアップロードはしません）。

## 導入方法

### 方法A: 通常ファイルのZIPを展開（推奨）

1. `ClassDiagramEditor-1.1.0.zip` を、Unityプロジェクトのルート（`Assets` フォルダがある場所）で展開します。
2. `Assets/ClassDiagramEditor/` 配下にRuntimeとEditorが配置されます。
3. すでに `Assets/ClassDiagramEditor/` がある場合は、先にそのフォルダを削除してから展開してください。

### 方法B: Package Managerでディスクから追加

1. このフォルダ（`class-diagram-editor-unity`）を任意の場所に置きます。
2. Unityで `Window > Package Manager` を開きます。
3. 左上の `+` から **Add package from disk...** を選び、このフォルダ内の `package.json` を選択します。
4. パッケージ `Class Diagram Editor` が追加されます。

### 方法C: ZIPを展開して追加

1. ソース一式のZIPを展開します。
2. 展開したフォルダについて、方法Bと同じ手順で `package.json` を指定します。

### 方法D: プロジェクト内に直接配置

展開したフォルダをプロジェクトの `Packages/` 配下、または `Assets/` 配下にコピーしても動作します。
`Assets/` 配下に置く場合は、`Runtime` と `Editor` のasmdefがそのまま使われます。
（`.meta` ファイルはUnityが初回インポート時に生成します。）

## 起動方法

Unityメニューの **`Tools > Class Diagram Editor`** からウィンドウを開きます。

## 基本操作（キャンバスGUI）

クラスカードの生成・線の接続・クラスの編集は、キャンバス上のGUI操作が中心です。
ツールバーと右パネルは補助として残しています。

- **作る**: 空のキャンバス中央の「クラスを作成」パネル、空白部分のダブルクリック（Classを生成して
  そのまま名前編集）、空白部分の右クリックメニュー（Class / Abstract / Interface / Enum / Struct）
  から、その位置にカードを生成できます。ツールバーの `+ Class` 等でも追加できます。
- **つなぐ**: カードを選択またはホバーすると上下左右に接続ポート（青い丸）が出ます。
  ポートから別カードへドラッグすると、ツールバーで選んだ関係の種類
  （継承／実装／関連／集約／コンポジション／依存）で関係を作成します。
  空白で離すと「新規カードを作って接続」メニューが出ます。Escでキャンセルできます。
  従来の「接続モード」（接続元→接続先の順にクリック）も使えます。
- **編集する**: カードのヘッダーをダブルクリック、またはF2で、カード上で直接名前を変更できます
  （Enter／外側クリックで確定、Escで取消）。選択中カードの上に出るクイックバーから
  フィールド／プロパティ／メソッド（Enumは列挙値）の追加、名前変更、複製、削除ができます。
  詳細な編集（型・修飾子・Unity設定など）は右パネルで行います。
- **右クリックメニュー**: カード上では名前変更・メンバー追加・複製・種類変更・接続元設定・削除、
  関係線上では種類変更・ラベル編集・削除、空白ではカード生成・全体表示・表示リセットができます。
- **その他**: カードはドラッグで移動、空白ドラッグ／右ドラッグでパン、マウスホイールでズーム。
  選択中カードの右下ハンドルで幅変更（Escで取消）、選択中の関係線は両端ハンドルを
  ドラッグして接続先を付け替えできます。Ctrl+D（MacはCmd+D）で複製。
- Undo / Redo（ツールバー、または Ctrl+Z / Ctrl+Shift+Z / Ctrl+Y）に対応しています。
  生成・接続・編集・複製・削除・幅変更・付け替えはすべてUndoできます。
- Deleteキーまたは「選択を削除」でクラス／関係を削除できます。
- 作業中の図と規約はEditorPrefsに保存され、ウィンドウを開き直しても復元されます
  （サイズが大きい場合は保存をスキップします）。

## Unity向け設定

クラスを選択し、右パネルの「Unity設定」で以下を設定できます。

- Unity基底クラス: なし / MonoBehaviour / ScriptableObject
- クラス属性: RequireComponent（型名）、DisallowMultipleComponent、AddComponentMenu、CreateAssetMenu（menuName / fileName）
- ライフサイクル関数: 基底クラスで使用可能なものだけが表示されます
  （Awake、OnEnable、Start、Update、FixedUpdate、LateUpdate、OnCollisionEnter 系、
  OnTriggerEnter 系、OnGUI、OnDrawGizmos 系、OnValidate、Reset、OnDisable、OnDestroy、
  OnApplicationFocus / Pause / Quit）。シグネチャは自動で正しく生成されます
  （例: `private void OnTriggerEnter(Collider other)`）。
- フィールド属性: SerializeField、SerializeReference、Header、Tooltip、Range、Min、HideInInspector
- メソッド設定: Coroutine（戻り値 `IEnumerator`、`yield break;` 本体）、ContextMenu

Unity固有の設定は「Unity向けC#」モードでのみ出力され、通常のC#生成には影響しません。
`using UnityEngine;` は、Unity基底クラス・属性・ライフサイクル・Unity型を使うファイルにだけ追加されます。

## コード規約（MD / PDF）

1. ツールバーの「コード規約」をONにし、「MD/PDFを読み込む」から規約ファイルを選択します。
2. 命名規則（クラス／メソッド／フィールド／privateフィールド／プロパティ／引数／定数／
   インターフェース／Enum）、メンバー順序、インデント、XMLドキュメント、using順序、
   名前空間形式、波括弧スタイル、フィールドのアクセス修飾子を構造化して抽出します。
3. 抽出結果は確認・編集・有効／無効の切り替えができます。原文も別に保持されます。
4. 意味を正確に判断できない行は「未構造化」として無効状態で保持され、推測では適用されません。
   必要な場合はキーと値を手動で設定して有効化してください。
5. 複数の規約セットを管理できます。同じキーで値が競合する場合は警告が表示され、
   競合するすべてのセットに優先順位（小さいほど優先）が設定され、最小値が1つに
   定まるまで、その規約は適用されません。外部HTML版で項目ごとに採用する規約を
   指定した場合は、その選択も規約JSON経由で引き継がれます。
6. 「規約JSON保存／読込」で規約セットをローカルファイルに保存・再読み込みできます。
   外部HTML版が保存した規約JSON（`fileName` / `rawText` / `rules` 形式）も読み込め、
   本ツールで保存した規約JSONは外部HTML版でも読み込めます。キー名や命名スタイルの
   表記差（`naming.const` / `naming.constant`、`UPPER_SNAKE` / `UPPER_SNAKE_CASE` など）は
   読み書きの際に変換されます。

生成時には規約が適用され、違反箇所はプレビューの警告欄に
「対象クラス／メンバー／違反した規約／修正提案」の形式で表示されます。
命名規則による改名は生成コード側でのみ行われ、クラス図データ自体は変更されません。

## コード生成と出力

1. ツールバーで生成モード（通常のC# / Unity向けC#）と対象Unityバージョン（初期値 `6000.3`）を設定します。
2. 「C#コード生成」を押すと、クラスごとの `.cs` プレビューと警告一覧が表示されます。
3. 生成先フォルダ（初期値 `Assets/Scripts/Generated`）を指定し、
   「全クラスをフォルダへ出力」または「表示中ファイルだけ出力」で書き出します。
4. 既存ファイルがある場合は、上書き／スキップ／キャンセルを確認します。確認なしに上書きしません。
5. 出力後は `AssetDatabase.Refresh()` を実行し、Unity Editorに反映します。

生成コードはUnity 6000.3以降のC#言語レベルでコンパイルできる範囲で出力します
（ファイルスコープ名前空間のような新しい構文はUnity向け生成では使わず、ブロック形式にフォールバックして警告します）。

### 不正なC#を出さないための処理

以下のケースは自動修正し、警告として表示します。

- structの `abstract` / `virtual` / `override` メンバー除去、structのprotectedメンバー修正
- interface継承の出力（基底インターフェースの欠落防止）
- 複数の基底クラスは先頭のみ採用
- 名前空間の識別子検証（予約語・数字始まりセグメントの修正）
- 同名型の警告とファイル名の重複回避（`Foo.cs` / `Foo_2.cs`）
- 許可外型の `const` を `static readonly` に変換
- `private abstract` を `protected abstract` に変換
- 型文字列の検証と、不正な場合の `object` / `void` へのフォールバック
- abstractメンバーを持つクラスへの `abstract` 修飾子付与、トップレベル型のアクセス修飾子修正
- ライフサイクル関数の重複生成防止、Coroutineの `IEnumerator` 化

## JSON連携（外部HTML版との共有）

- 「JSON保存」で共通形式のクラス図JSONを保存し、「JSONを開く」で読み込みます。
- 外部HTML版で作成したJSONも読み込めるよう、キー名の別名や表記ゆれを吸収します
  （`nodes` / `edges`、`kind` / `type`、`position` オブジェクト、修飾子リスト、
  関係の接続先をクラス名で指定する形式、関係種別の日本語表記など）。
- 読み込み時に解釈できなかった関係（接続先が見つからないもの）は除外されます。
- 本ツールで保存したJSONは、外部HTML版の形式（version 2: `kind` は
  `class` / `abstract` / `interface` / `enum` / `struct`、関係は `fromId` / `toId` / `type`、
  メンバー修飾子は `isStatic` など、引数は `params`、Unity基底クラスは
  `unity.base` の `mono` / `scriptable`、ライフサイクルは `unity.lifecycle`）で
  書き出すため、外部HTML版へ戻しても関係線・メンバー・Unity設定が保持されます。
  旧バージョン（1.0.0）が保存したJSONも読み込めます。
- 外部HTML版で設定した MonoBehaviour / ScriptableObject、ライフサイクル関数、
  RequireComponent / DisallowMultipleComponent / AddComponentMenu / CreateAssetMenu、
  フィールドの Range / Min などの属性も、JSON経由で本ツールに引き継がれます。

## フォルダ構成

```
class-diagram-editor-unity/
├── package.json
├── README.md
├── Runtime/
│   ├── ClassDiagramEditor.Runtime.asmdef   (UnityEngine非依存)
│   ├── DiagramModel.cs                     (モデル、ライフサイクル定義)
│   ├── MiniJson.cs                         (自前JSONパーサ／ライタ)
│   ├── DiagramSerializer.cs                (共通JSON形式、寛容なインポータ)
│   ├── CodingRules.cs                      (規約解析、PDFテキスト抽出、競合解決)
│   └── CodeGenerator.cs                    (通常C#／Unity向け生成、規約適用、警告)
└── Editor/
    ├── ClassDiagramEditor.Editor.asmdef
    ├── ClassDiagramEditorWindow.cs         (ウィンドウ、ノードキャンバス、プロパティパネル)
    ├── ClassDiagramEditorWindow.GuiCanvas.cs (キャンバスGUI操作: 生成・接続・編集)
    └── ClassDiagramEditorWindow.RulesPreview.cs (規約管理、プレビュー、ファイル出力)
```

## 制限事項

- 画面上でのマウス操作そのものは未確認です（実Editor batchmodeでのインポート・コンパイル・GUI操作ロジック確認は済み。上記の注記参照）。
- IMGUIベースのため、ノードのテキストはズームに応じて概ね追従しますが、
  GraphViewのような高度な選択・整列機能はありません。
- PDFテキスト抽出はベストエフォートです。スキャンPDF、ToUnicodeマップのない
  カスタムエンコーディングのPDFでは抽出できず、OCRが必要になります。
- コード規約の自動解析は、命名規則・メンバー順序・インデントなどの基本項目が対象です。
  文章で書かれたその他の規約は未構造化として保持され、自動適用されません。
- 生成されるメソッド本体は空（戻り値がある場合は `NotImplementedException`、
  Coroutineは `yield break;`）です。処理内容は生成後に実装してください。
- ジェネリック型パラメータを持つクラス定義、ネスト型、コンストラクタの生成には対応していません。
  型欄に `List<int>` のようなジェネリック型を書くことはできます。
- 生成先フォルダはプロジェクト内の `Assets` 配下のみ指定できます。
