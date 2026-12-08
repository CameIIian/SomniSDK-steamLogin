# 検証結果

実施日: 2026-12-08（日本時間）

## 成功した検証

- Unity **6000.3.28f1** で、拡張を追加した SDK プロジェクト全体のインポート・スクリプトコンパイルが成功。`unity-import.log` の終了コードは 0。
- インストール済みの Unity / SDK DLL を参照した、Windows ヘルパーと Editor 拡張のコンパイルが成功。
- 認証元 URL の判定、類似ドメイン・HTTP・異なるポート・ユーザー情報付き URL の拒否、トークンの形式、nonce、不完全/過大な IPC メッセージ、Windows 名前付きパイプの往復など **35 項目**が成功。
- Unity 内でも `UnityIntegrationCheck.Run` を実行し、次のすべてに成功。`unity-integration.log` に `STEAM_LOGIN_CHECK: ALL PASS`、Unity 終了コード 0 を記録。
  - 元 SDK の内部 getter から取得した認証先: `https://identity.somniumspace.org/v3/identity/api/Account/GetUserSDK`
  - Unity Mono 上で、現在の Windows ユーザーに限定したパイプ権限設定と実際の通信。
  - 4 個のヘルパーペイロードの存在確認。
- Microsoft WebView2 のネイティブローダーと、インストール済み Evergreen Runtime の取得を検証。
- `.unitypackage` の内容、拡張を追加した SDK コピー、配布物ハッシュの整合性を検証。
- 提供された元 SDK **1,348 ファイルすべて**が、作業開始時の SHA-256 と一致。

## 実アカウントによる未実施項目

- WebView2 上での実際の Steam サインインと Somnium サイトへのリダイレクト。
- 有効な実ユーザートークンによる SDK 認証の成功・権限確認。
- アバターの実アップロードとゲーム内での確認。
- Steam Guard / CAPTCHA / 二要素認証 / 初回登録・連携 / 停止アカウントなど、各種アカウント条件の実動作。

これらの完了を偽って成功表示する実装にはしていません。公式 SDK 認証先が SDKUserDTO を返し、有効なユーザー ID とトークンが得られた場合だけ SDK にログイン状態を設定します。ローカルのトークン形式確認は署名検証の代用ではありません。

## 参照した公開情報

- 公式ログインページ: https://somniumspace.com/en/auth
- 同ページの公開 JavaScript `main.0872eb42.js` で Steam ログイン開始 API と `localStorage.user.token` の保存形式を確認。
- 認証なしの公式 Steam ログイン開始 API が Steam OpenID の URL を返すことを確認。
- WebView2 配布要件: https://learn.microsoft.com/en-us/microsoft-edge/webview2/concepts/distribution
- 固定バージョン Microsoft.Web.WebView2 **1.0.3650.58** を公式 NuGet から取得。ダウンロードしたパッケージの SHA-256: `911a472128c82ac8baa0c486c23342cc9dd6e7dc50d754e676726642ca065c60`

SDK DLL は読み取り調査のみ実施。拡張済みコピーにも DLL パッチは適用していません。
