# GitHub 公開前の確認結果

確認日: 2026-12-08（日本時間）

## 結論

**ソースの公開範囲とライセンスは整理しましたが、現状の実装を無条件に公開・配布して問題ないとは判断できません。Somnium Space 運営による本方式の明示的な許可は確認できていません。**

## 公式規約との関係

[Somnium Space 公式規約](https://somniumspace.com/en/documentation/worlds/your-first-world?modal=terms_of_service)
の第7.1条は公式クライアント・公式SDK・明示的に承認したインターフェースからのアクセスを定め、未承認のアプリケーションによるアクセスを制限しています。第7.2条には認証システムへの干渉、通信の再利用、内部ロジック等の解析に関する制限があります。

この追加実装は公式サイトでユーザー本人が認証したトークンを専用ヘルパーからSDKへ引き継ぎ、SDKの非公開URLクラスをリフレクションで参照します。開発時にはSDK DLLの読み取り解析も行っています。これらが承認されたSDK拡張に該当するかは規約本文だけで確定できず、公開・配布・利用前に運営へ適用可否を確認する必要があります。DLLを書き換えないことやソースだけの公開であることだけでは、この問題は解消しません。

運営に確認する事項は、Steamログイン後のセッションをSDKへ渡す方式、専用WebView2ヘルパーの使用、SDK内部APIの参照、拡張コードと単体パッケージの公開・配布の可否です。確認の依頼は送信していません。

公式ダウンロードページはSDKの入手方法を案内していますが、今回確認した範囲ではSDK全体の再配布・再ライセンスの許可は確認できませんでした。そのため元SDKやSDK込みプロジェクトを公開対象から除外しています。

## Git の公開対象

- 追加実装の C# ソースとテスト。
- 選択したビルド・パッケージ生成ツール。
- README、MITライセンス、第三者ライセンス表記、この確認結果、要約した検証結果。

元SDK、`Output/`、ダウンロードした依存物、コンパイル済みバイナリ、パッケージ生成先、Unityキャッシュ、ユーザー設定、生ログ、SDK解析の出力・調査用スクリプトは `.gitignore` で除外します。公開候補のテキストに実際の認証トークン、APIキー、パスワード、個人の絶対パスは検出されていません。テスト内のトークン・nonceはダミー値です。

作業時点ではこのディレクトリに `.git` はなく、既存のコミット履歴は調査できません。`.gitignore` はすでに追跡中のファイルや過去のコミットからデータを削除しません。また `git add -f`、GitHub Releases への手動添付、別の場所で作ったアーカイブには適用されません。

## ライセンスと配布物

追加実装には [MIT License](LICENSE) を付けました。改変・再配布・商用利用が可能で、著作権表示とライセンス文の保持が必要です。元SDKや第三者ソフトウェアの権利・利用条件を変更するものではありません。

WebView2の取得パッケージは再配布を認めていますが、著作権・条件・免責文を同梱する必要があります。[THIRD_PARTY_NOTICES.md](THIRD_PARTY_NOTICES.md) と生成パッケージ内の `WebView2-LICENSE.txt` に記載します。

ローカルの `Output/SomniumSpaceSDK_3.2.1_SteamLogin/` は元SDKを含みます。Gitで除外されていても、このフォルダやフォルダ全体のZIPを公開用リリースに添付しないでください。追加分だけの `.unitypackage` も、上記の運営確認と実アカウントでの動作検証が未完了です。

参照:

- [公式規約](https://somniumspace.com/en/documentation/worlds/your-first-world?modal=terms_of_service)
- [SDKの公式入手方法](https://somniumspace.com/en/documentation/getting-started/download-install)
- [MITライセンス](https://opensource.org/license/mit)
- [WebView2の配布要件](https://learn.microsoft.com/en-us/microsoft-edge/webview2/concepts/distribution)
