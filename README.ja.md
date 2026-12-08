# Somnium SDK Steam ログイン拡張

非公式の Windows Unity Editor 拡張です。Steam認証をSDKの既存ログイン機能へ引き継ぎます。

**公開・配布前の運営確認が必要です。** 公式規約には未承認アプリのアクセスや内部解析に関する制限があります。本方式が許可されることは確認できていません。[公開前の確認結果](PUBLICATION_REVIEW.ja.md)を参照してください。

- **ソース・ビルドツール**: [`SteamLoginExtension/`](SteamLoginExtension/)
- **利用・ビルド手順**: [`SteamLoginExtension/README.ja.md`](SteamLoginExtension/README.ja.md)
- **検証結果と未実施項目**: [`SteamLoginExtension/verification/RESULTS.ja.md`](SteamLoginExtension/verification/RESULTS.ja.md)
- **追加実装のライセンス**: [MIT](LICENSE)（改変・再配布・商用利用可。著作権表示・ライセンス文を保持）
- **第三者の権利と表記**: [`THIRD_PARTY_NOTICES.md`](THIRD_PARTY_NOTICES.md)

GitHub向けのソースには元SDK、アバター、Unityプロジェクト、依存DLL、生成物、生ログを含めません。SDKは[公式ページ](https://somniumspace.com/en/documentation/getting-started/download-install)から別途取得してください。

ローカルに配置する元SDKは `SomniumSpaceSDK_3.2.1/`、再ビルドした配布物は `Output/`、開いて使うSDKコピーは `Output/SomniumSpaceSDK_3.2.1_SteamLogin/` に分離します。これらは `.gitignore` で除外します。

Windows 64-bit、Unity 6000.3.28f1、Microsoft Edge WebView2 Runtime が必要です。
Unity の **Somnium SDK > Steam Login** から利用します。

コンパイルと Unity 内の認証先取得・IPC テストは完了しています。実アカウントでの Steam ログインからアバターアップロードまでの確認は未実施です。
