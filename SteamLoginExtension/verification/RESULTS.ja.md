# 検証結果

実施日: 2026-12-08（日本時間）

## 利用者による確認

1.0.1 提供後、利用者から「問題なく動作しました」との報告を受けています。以下の開発環境での検証結果とは区別して記録します。報告には個別のアカウント条件やアバターのアップロード結果の詳細は含まれていないため、それらを網羅して確認済みとは扱いません。

## 1.0.1: インポート画面の NullReferenceException 修正

1.0.0 の `.unitypackage` は、GZIP内部のファイル名に外側の `.unitypackage` 名が入っていました。Unity標準エクスポートの `archtemp.tar` と異なり、Unityのネイティブ読込では0件になり、インポート一覧の空ルートを処理する際に `PackageImportTreeView.RecursiveComputeEnabledStateForFolders` で例外が発生しました。

生成処理のGZIP内部名を明示的に `archtemp.tar` へ修正し、TARもUnity標準と同じGNU形式・GUIDフォルダー項目付きにしました。GUIDと追加コードの内容は維持しています。検証ツールにもGZIP内部名・TARヘッダー・フォルダー項目・全アセットの存在確認を追加しました。

Unity **6000.3.28f1** で次の回帰検証を実施しました。

- 旧版の実パッケージを読ませ、0件と報告された後にユーザー報告と同じNullReferenceExceptionを再現。`package-import-before.log` に記録。
- Unity標準機能でエクスポートした比較用パッケージが16項目と認識され、一覧を生成できることを確認。
- 修正版1.0.1が16項目（フォルダー3個・ファイル13個）と認識され、インポート画面と同じツリー生成、「All / None」の再計算に成功。`package-import-after.log` に記録、終了コード0。
- 生成SDKコピーから拡張だけを退避した状態で1.0.1を新規インポート。13ファイルの配置、Editorアセンブリのコンパイル・ロード、`Somnium SDK/Steam Login` のメニュー属性を確認。`package-import-install.log` に成功と終了コード0を記録。

回帰テストのソースは `SteamLoginExtension/tests/PackageImportRegressionCheck.cs` です。上記ログと旧版パッケージはローカルの検証ディレクトリだけに保存し、Gitには含めません。旧版配布物は `Output/` から退避しています。

前回のファイル内容比較・SDKコピーのコンパイルでは `.unitypackage` 自体をUnityが読む経路を検証できていませんでした。今回の検証はその不足を補うものです。開発環境での実アカウントのSteamログイン・アップロードは未実施です。利用者による動作報告は上記に記録しています。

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

## 開発環境で実アカウントによる検証を行っていない項目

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
