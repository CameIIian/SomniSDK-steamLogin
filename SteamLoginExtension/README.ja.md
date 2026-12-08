# Somnium SDK Steam ログイン拡張
`Somnium Space SDK 3.2.1` 向けの非公式　Steam 認証用スクリプト。

## 動作環境

| 項目 | 条件 |
| --- | --- |
| OS | Windows 64-bit |
| SDK | Somnium Space SDK 3.2.1 |
| Unity | 6000.3.28f1 |
| ログイン画面 | Microsoft Edge WebView2 Evergreen Runtime |
| Windows ヘルパー | .NET Framework 4.8 |
| アカウント | Steam連携 |

WebView2 Runtime がない場合は、[Microsoft の公式ページ](https://developer.microsoft.com/microsoft-edge/webview2/)から入手すること。
Steam のシークレットの取得は無し。

## 導入
### 既存の SDK プロジェクトに追加する

1. UnityHubからSomnium SDKが導入済みのUnityを起動。
2. `Assets` > `Import Package` > `Custom Package…` で `SomniumSteamLogin-1.0.1.unitypackage` をインポート。
3. **Somnium SDK > Steam Login** が表示されることを確認。

SDKは[公式配布元](https://somniumspace.com/en/documentation/getting-started/download-install)から別途取得すること。

## ログイン
1. Unity の **Somnium SDK > Steam Login**。
2. **Steam でログイン** を押下。
3. Webviewから Steamページで認証。Somnium のログインページが表示された場合は `Login with Steam`。
4. 認証成功後、画面下部の **このアカウントで SDK にログイン** を押下。
5. Unity 側でのログイン成功を確認が取れたら完了。

ログイン成功は、公式サーバーによる SDK 用の認証が完了した後に表示します。アップロードの権限、アバターの検証、ビルドとアップロード自体は既存 SDK の処理に従います。

中断する場合は Unity 側の **キャンセル** を押すか、専用ウィンドウを閉じます。ログアウトする場合は **SDK からログアウト**、または既存 SDK のログアウト機能を使います。

## 保存とセッションの扱い
- 通常のブラウザーとは別の WebView2 プロファイルをログインごとに作成する。
- プロファイルは `%TEMP%/SomniumSteamLogin/<ランダムID>` に作成し、終了時に削除を試みる。強制終了やファイルロックで残る場合がある。
- Unity に渡した後のログイン情報は、元 SDK の保存処理に従う。ログイン維持のチェックは SDK の `RememberMe` 設定へ反映。
- 追加実装はトークンをログ、コマンドライン、独自のトークンファイルに出力しない。SDK 自体の保存処理は置き換えない。
- 認証待ちは最大 5 分、SDK への検証待ちは最大 45 秒。キャンセル・終了・Unity のアセンブリリロード後に返った結果は適用しない。
- ログイン用の EXE と DLL は、利用時に `Library/SomniumSteamLogin/Helper/` へ展開して起動。EXE を単体で起動する必要無し。

# 以下の内容は人間が精査していません、気になる人はAIにでも読ませてください。

## 実装の概要

Windows ヘルパーが公式の Steam ログイン開始 API を呼び、返された Steam OpenID ページを WebView2 に表示します。開始 API を利用できない場合は公式 Somnium ログインページを表示します。

ヘルパーは `https://somniumspace.com` のトップレベルページにある `localStorage.user.token` を読み、利用者が引き継ぎボタンを押した後、現在の Windows ユーザーに制限した名前付きパイプと使い捨て nonce で Unity に渡します。

Unity 側は元 SDK の `NetworkManager.TryLoginByToken` で認証します。有効な SDK 用ユーザー情報が得られた場合だけ、`DataController.RememberMe`、`Token`、`User` を設定し、既存のログイン通知を発生させます。トークンの形式確認だけでログイン成功にはしません。

SDK の内部 URL クラスから getter 2 個を読み取る部分にはリフレクションを使っています。本番の認証先を確認してから開始し、処理中に SDK の認証先が変わった場合も結果を適用しません。SDK や公式サイトの仕様変更時は再検証が必要です。

## ソースと生成物

以下のパスは、ソースリポジトリのルートからの相対パスです。

| パス | 内容 |
| --- | --- |
| `SomniumSpaceSDK_3.2.1/` | 別途配置する元 SDK。ビルド・生成時は読み取りのみ |
| `SteamLoginExtension/src/Editor/` | Unity のメニュー、ログイン状態の反映 |
| `SteamLoginExtension/src/Helper/` | Windows ログインウィンドウ |
| `SteamLoginExtension/src/Shared/` | 入力検証、IPC、Windows のパイプ権限 |
| `SteamLoginExtension/tests/` | 通信・Runtime・Unity・インポート回帰テスト |
| `SteamLoginExtension/tools/` | 依存物取得、ビルド、生成、整合性確認 |
| `SteamLoginExtension/build/` | コンパイルした EXE / DLL とテスト実行ファイル |
| `SteamLoginExtension/dependencies/` | 取得した WebView2 ライブラリとライセンス |
| `SteamLoginExtension/package/Assets/SomniumSteamLogin/` | パッケージ化する追加 Assets |
| `Output/SomniumSteamLogin-1.0.1.unitypackage` | 既存プロジェクトに追加するパッケージ |
| `Output/SomniumSteamLogin-1.0.1-Assets.zip` | 同じ追加 Assets の ZIP |
| `Output/SomniumSpaceSDK_3.2.1_SteamLogin/` | 元 SDK のコピーへ拡張を追加した Unity プロジェクト |
| `Output/SHA256SUMS.json` | 生成した配布ファイルの SHA-256 |

元 SDK、依存物、生成物、生ログは `.gitignore` で除外します。ソースを変更する場合は `src/` を編集してください。生成先を直接編集すると再生成時に上書きされます。

## 再ビルド

Windows で、Python 3.11 以上、対象 Unity、`dotnet` コマンドから Unity 同梱 Roslyn を実行できる .NET 環境を用意します。SDK 3.2.1 はリポジトリ直下の `SomniumSpaceSDK_3.2.1/` に配置します。

リポジトリのルートで次を実行します。

```powershell
python SteamLoginExtension/tools/fetch-webview2.py
./SteamLoginExtension/tools/build.ps1
python SteamLoginExtension/tools/package.py --copy-sdk
python SteamLoginExtension/tools/verify-package.py
```

`build.ps1` の既定の Unity パスは `C:/Program Files/Unity/Hub/Editor/6000.3.28f1/Editor/Data` です。インストール先が異なる場合は、ビルド時に指定してください。

```powershell
./SteamLoginExtension/tools/build.ps1 -UnityData 'D:/Unity/6000.3.28f1/Editor/Data'
```

ビルド処理ではヘルパーと Editor 拡張をコンパイルし、WebView2 Runtime の読み込みと 35 項目のプロトコルテストを実行します。必要な .NET ランタイムは、指定した Unity の `DotNetSdkRoslyn/csc.runtimeconfig.json` に従います。

WebView2 は Microsoft 公式 NuGet から固定バージョン **1.0.3650.58** を取得します。取得元とパッケージの SHA-256 は `SteamLoginExtension/dependencies/WebView2/provenance.json` に保存します。ライセンスは生成物にも同梱します。

`package.py` は元 SDK を変更せずに配布物を生成します。`--copy-sdk` を付けると SDK コピーも作成・更新するため、既存の生成先へ加えた変更は上書きされる可能性があります。`verify-package.py` は生成物と SDK コピーが揃った状態で実行してください。

元 SDK の変更を確認する場合は、作業前に一度 `python SteamLoginExtension/tools/sdk-integrity.py --record` でローカルのハッシュ基準を保存し、作業後に `python SteamLoginExtension/tools/sdk-integrity.py` を実行します。基準 JSON は Git に含めません。

## 動作確認と変更履歴
検証の詳細はソース版の `SteamLoginExtension/verification/RESULTS.ja.md` に記載しています。

## アンインストール
SDK からログアウトして Unity と専用ログインウィンドウを閉じ、インポート先の `Assets/SomniumSteamLogin/` と `Assets/SomniumSteamLogin.meta` を削除します。必要に応じて `Library/SomniumSteamLogin/` も削除できます。元 SDK の DLL を差し戻す操作は不要です。

## ライセンスと公開時の確認
追加実装は [MIT License](../LICENSE) です。著作権表示とライセンス文を保持すれば、改変・再配布・商用利用が可能です。元 SDK や第三者ソフトウェアは[それぞれのライセンス](../THIRD_PARTY_NOTICES.md)に従います。
