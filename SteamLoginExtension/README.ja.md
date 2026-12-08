# Somnium SDK 3.2.1 Steam ログイン拡張

非公式の Windows Unity Editor 拡張です。元 SDK の DLL は変更しません。

公開・配布・利用前に、[公開前の確認結果](../PUBLICATION_REVIEW.ja.md)に記載した公式規約との関係を確認してください。本方式に対する運営の許可は未確認です。追加実装のライセンスは[MIT](../LICENSE)、第三者ソフトウェアは[それぞれのライセンス](../THIRD_PARTY_NOTICES.md)に従います。

GitHubのソース取得直後には元SDKや `Output/` は含まれません。SDKは[公式配布元](https://somniumspace.com/en/documentation/getting-started/download-install)から別途取得し、必要な条件と許可を確認したうえで、後述の再ビルド手順を実行してください。

## ファイルの区分

- `SomniumSpaceSDK_3.2.1/`: 提供された元 SDK。そのまま保持します。
- `SteamLoginExtension/src/`: 今回作成した拡張と Windows ログインヘルパーのソース。
- `SteamLoginExtension/package/Assets/SomniumSteamLogin/`: インポート用の追加ファイル。
- `Output/SomniumSpaceSDK_3.2.1_SteamLogin/`: 元 SDK のコピーへ拡張を追加した、開いて使うための Unity プロジェクト。
- `Output/SomniumSteamLogin-1.0.0.unitypackage`: 既存 SDK プロジェクトへ追加する配布物。
- `Output/SomniumSteamLogin-1.0.0-Assets.zip`: 同じ追加 Assets の ZIP。

## 利用方法

1. Windows 64-bit、Unity **6000.3.28f1**、Microsoft Edge **WebView2 Evergreen Runtime** を用意します。
   Runtime がない場合: https://developer.microsoft.com/microsoft-edge/webview2/
2. Unity Hub から `Output/SomniumSpaceSDK_3.2.1_SteamLogin` を開きます。
   既存プロジェクトに追加する場合は `SomniumSteamLogin-1.0.0.unitypackage` をインポートします。
3. メニュー **Somnium SDK > Steam Login** を開き、**Steam でログイン** を押します。
4. 専用画面の公式 Steam ページで認証します。公式 Somnium サイトが表示された場合は **Login with Steam** を選択します。
   初回は Somnium アカウントの登録、Steam との連携、公式サイトが要求する認証を先に完了してください。
5. Somnium のログインが完了したら、専用画面下部の **このアカウントで SDK にログイン** を押します。
6. Unity 側に成功表示とニックネームが出たら、アバターを選択して既存の **Build & Upload** を使います。

実アカウントでの最終ログイン・アバターのアップロードは利用者の操作が必要です。成功表示は公式 SDK 用エンドポイントによる検証が完了した後にだけ表示します。

## 認証の流れ

1. Windows ヘルパーが WebView2 の専用プロファイルで、公式の `GET https://identity.somniumspace.org/v3/identity/api/Steam/login` を呼び出します。
2. 返された公式 Steam OpenID ページでユーザーが認証します。Steam のアプリ ID、API キー、パスワードを拡張の設定に保存する必要はありません。
3. 公式 Somnium サイトが保存する `localStorage.user.token` を、`https://somniumspace.com` のトップレベルページでだけ取得します。
4. ユーザーが SDK への引き継ぎを押すと、現在の Windows ユーザーに制限した名前付きパイプと使い捨て nonce で Unity に渡します。
5. 元 SDK の `NetworkManager.TryLoginByToken` と SDK 自身の URL を使い、SDK 用ユーザー情報をサーバーから取得します。
6. 成功した場合だけ `DataController.Token`、`DataController.User` を標準ログインと同じ順序で設定します。SDK の既存ログイン通知が発生し、アップロード機能から認識されます。

本番サイトのトークンを別のサーバーへ送らないよう、SDK のテストサーバーモードでは開始を拒否します。SDK 内部の URL クラスの getter 2 個を読み取る部分のみリフレクションを使っています。SDK のバージョン更新時は再検証してください。

## 保存と終了

- 追加実装はトークンをログ・コマンドライン・独自のトークンファイルに出力しません。
- Unity への引き継ぎ後は **元 SDK の保存処理**を使います。「次回もログインを維持する」は SDK の `RememberMe` 設定です。SDK 標準の保存先を独自の暗号化保管に変更するものではありません。
- ヘルパーは通常のブラウザーのプロファイルを使用しません。専用プロファイルは `%TEMP%/SomniumSteamLogin/<ランダムID>` に作られ、通常終了時に削除を試みます。OS による強制終了やファイルロックで残る場合があります。
- 通信待ちは最大 5 分、SDK 検証待ちは最大 45 秒です。キャンセル、ウィンドウ終了、Unity のリロード後に遅れて返った認証を適用しません。
- ログアウトは同じウィンドウの **SDK からログアウト**、または既存 SDK のログアウトを使います。

## 制限と検証

対象は Windows 64-bit Unity Editor と提供された SDK **3.2.1** です。macOS/Linux やゲーム実行時の Steamworks ログインは対象外です。

公式サイトの Steam ログイン、WebView2 上のページ表示、SDK のトークン変換が利用できることに依存します。公式サイトの仕様や Steam の埋め込みブラウザー方針が変わった場合は追従が必要です。認証拒否・未連携・期限切れは成功扱いにせずエラーになります。

テストの実施結果と未実施項目は `SteamLoginExtension/verification/RESULTS.ja.md` を参照してください。

## 再ビルド

Python 3.11 以上、対象 Unity のインストール、およびインストール済み .NET ランタイムを使用します。追加のビルドツールのグローバルインストールは不要です。

```powershell
python SteamLoginExtension/tools/fetch-webview2.py
./SteamLoginExtension/tools/build.ps1
python SteamLoginExtension/tools/package.py --copy-sdk
```

`fetch-webview2.py` は Microsoft 公式 NuGet の固定バージョン **1.0.3650.58** を取得します。取得元とパッケージの SHA-256 は `dependencies/WebView2/provenance.json` にあります。WebView2 の配布ライセンスはパッケージ内の `WebView2-LICENSE.txt` に同梱します。

元SDKの変更確認を行う場合は、作業前に `python SteamLoginExtension/tools/sdk-integrity.py --record` でローカルのハッシュ基準を保存し、作業後に `python SteamLoginExtension/tools/sdk-integrity.py` を実行します。基準JSONはGitに含めません。再ビルドとパッケージ生成は元SDKに書き込みません。

## アンインストール

インポート先の `Assets/SomniumSteamLogin` と `.meta`、必要に応じて `Library/SomniumSteamLogin` を削除します。元 SDK の DLL を差し戻す操作は不要です。
