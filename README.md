# CRC3D3.ShaderServant

ModItemExplorer でオブジェクトを生成するときに、外部シェーダーを使う BepInEx プラグインです。

## 導入

1. ゲームを終了します。
2. `IMaterialProvider` に対応した `CRC3D3.ModItemExplorer.Plugin.dll` と `CRC3D3.ShaderServant.dll` を `BepInEx\plugins` 配下に置きます。
3. ゲーム本体と同じ場所に `ShaderServantPacks` フォルダーを作ります。
4. シェーダーと既定のマテリアルを含む AssetBundle をその直下に置きます。NPR 用のパック名は `nprshaders` です。
5. ゲームを起動し、`ShaderServantPacks\ShaderReport.txt` で読み込んだシェーダー名とマテリアル名を確認します。
6. ModItemExplorer から対象のアイテムを生成します。パックを追加したらゲームを再起動します。

## マテリアルの選択

- `foo_NPRMAT_NPRToon_.mate` には `com3d2mod_NPRToon_` を使います。最後の `_NPRMAT_` 以降が検索対象です。
- 一致しない場合は既定マテリアル名、シェーダー名の順にパック内を検索します。どちらも見つからない場合は ModItemExplorer 標準の変換を使います。
- `_SSKEYWORD` で終わる float は、末尾を除いた名前を大文字にしてキーワードに使います。値が 1 のときに有効になります。NPR の `Toggle` を含む float には `_ON` を付けます。
- キューブマップ用のプロパティには `cube` と `tex2d` のどちらも使えます。横一列、縦一列、十字、正距円筒図法、球面マップに対応します。

CRC3D3 の URP で旧シェーダーを表示するため、対象オブジェクトの `ForwardBase` パスを追加描画します。`ForwardAdd` の追加光源や COM3D2 固有のキャラクター用ステンシル処理は対象外です。

## ビルドと配備

両リポジトリを同じ親フォルダーに置きます。ゲームを終了し、親フォルダーで ModItemExplorer から順にビルドします。ビルドだけ行う場合は `-p:Deploy=true` を省きます。

```powershell
dotnet build .\CRC3D3.ModItemExplorer.Plugin -c Release -p:GameDir="D:\CRC 3D 3" -p:Deploy=true
dotnet build .\CRC3D3.ShaderServant\NPLShading -c Release -p:GameDir="D:\CRC 3D 3" -p:Deploy=true
```

## ライセンス

GPL-3.0 です。全文は [LICENSE.txt](LICENSE.txt) にあります。

このプラグインは、krypto5863 氏の [COM3D2.ShaderServant](https://github.com/krypto5863/COM3D2.ShaderServant) を kidonaru が改変したものです。2026 年 12 月に CRC 3D 3 向けに移植し、ModItemExplorer で使うようにしました。変更内容は Git の履歴で確認できます。
