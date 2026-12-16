# バージョン更新チェックリスト

版番号を書いているファイルは `VERSION` と `src/player.fs` の 2 つである。インストーラーの版番号は `build-installer.ps1` が `VERSION` から読み、Inno Setup に `/DAppVersion` として渡す。

1. `VERSION` を更新する。
2. `src/player.fs` の `USAGE` の 1 行目(`Sigma C64 0.1.0 ...`)の版番号を更新する。
3. `.\scripts\test.ps1` で全試験を実行する。
4. `sigma play.fs --help` と、`.\scripts\build-release.ps1` が最後に実行する `dist\release\c64.exe --help` の版番号を確かめる。
5. `dist\release` に `VERSION` がコピーされていることを確かめる。
6. 配布物は利用者が `.\scripts\build-installer.ps1 -Sign` で作る。署名には環境変数 `CODESIGN_CERT` を使い、実行ファイル・インストーラー・アンインストーラーの署名を確かめる。
7. ROM・ゲーム・試験用のデータが `dist\release` とインストーラーに入っていないことを確かめる。

コミット・タグ・プッシュは、利用者からその依頼の中で明示された場合だけ行う。
