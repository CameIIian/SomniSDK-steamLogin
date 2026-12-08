# Somnium SDK Steam ログイン拡張
Somnium Space SDK **3.2.1** に、Steam アカウントでログインするためのメニューを追加する非公式の Windows Unity Editor 拡張。

公式サイトでの Steam 認証を SDK に引き継ぎ、既存の **Build & Upload** やコンテンツ管理機能で利用できるログイン状態を設定する。

## 動作環境

- Windows
- Somnium Space SDK 3.2.1
- Unity 6000.3.28f1
- Microsoft Edge WebView2 Evergreen Runtime

## 導入と使い方

1. Somnium SDKをインストール済みのUnityを準備
2. `SomniumSteamLogin-1.0.1.unitypackage` をインポート
2. `Somnium SDK` > `Steam Login` を開き、`Steam でログイン` を押下
3. Webviewで Steam認証
4. 認証後`このアカウントで SDK にログイン`を押下
5. Unity 側に成功表示とニックネームが出ることを確認

※ SDKは[公式配布元](https://somniumspace.com/en/documentation/getting-started/download-install)から別途取得すること。

※ リビルドが必要な場合は、 [再ビルド手順](SteamLoginExtension/README.ja.md#再ビルド) を参考に生成すること。

## 動作確認
詳細は[検証結果](SteamLoginExtension/verification/RESULTS.ja.md)を参照。

## ライセンスと公開時の確認
基本的に [MIT License](LICENSE)。

Somnium SDK、Unity、Steam、WebView2 はそれぞれの条件に従う。

詳細は[第三者ライセンス表記](THIRD_PARTY_NOTICES.md)を確認すること。
