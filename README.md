# Sigma C64

Sigma(FORTH/Σ 0.15.10 全部入り版)で書いた Commodore 64 のエミュレーターです。
PAL(既定)と NTSC の C64 を扱い、BASIC V2 とゲームが動きます。

- 対象: CPU(6510)、VIC-II、CIA、SID、キーボード、ジョイスティック
- プログラムの読み込み: PRG、D64・T64・RP9 の最初のプログラム。1541 ディスクドライブとカートリッジは扱いません。
- ROM は同梱しません。KERNAL 901227-03、BASIC 901226-01、CHARGEN 901225-01 を利用者が用意します。

## 起動

ROM を `roms/` に置き、このフォルダーをカレントディレクトリにして実行します。
ROM のファイル名は `c-64-kernal.rom`・`c-64-basic.rom`・`c-64-chargen.rom`、または `kernal`・`basic`・`chargen` です。
別の場所にある場合は `--roms` でフォルダーを、`--kernal` などで個々のファイルを指定します。

```powershell
# BASIC が起動する
sigma play.fs

# プログラムを読み込んで実行する(PRG、D64、T64、RP9)
sigma play.fs --prg "ゲームのパス.rp9"

# NTSC で起動する
sigma play.fs --ntsc

# 引数の一覧
sigma play.fs --help
```

`--prg` で指定したファイルは、画面に `READY.` が出た後にメモリへ置きます。
読み込み先が $0801(BASIC のプログラム)なら `RUN` を打ち込んで実行します。
それ以外の読み込み先なら置くだけにして、コンソールに表示したアドレスを `SYS` で呼び出します。

D64・T64・RP9 からは、最初のプログラムだけを取り出します。ディスクドライブを使わないためです。
イントロの後にディスクから続きを読むゲームは、その時点で止まります。
未定義の命令で止まった場合は、そのアドレスと理由をコンソールに表示します。

RP9 の中には遊び方の説明(`rp9-help-en.txt`)が入っています。ZIP として開いて読めます。

単体の実行ファイル `c64.exe` を作った後は、Sigma や Forth のソースを指定せずに同じ引数で起動できます。

`--roms` を指定せず、起動したフォルダーの `roms\` に KERNAL がない場合は、`%LOCALAPPDATA%\SigmaC64\roms\` から ROM を読みます。
インストール版(`%LOCALAPPDATA%\Programs\SigmaC64\c64.exe`)では、このフォルダーに ROM を置きます。インストーラーがフォルダーを作ります。

## 配布物の作成

```powershell
.\scripts\build-release.ps1              # dist\release に c64.exe と文書を置く
.\scripts\build-installer.ps1 -Sign      # Inno Setup 6 でインストーラーを作り、署名する
```

`-Sign` は環境変数 `CODESIGN_CERT` の証明書で、実行ファイル・インストーラー・アンインストーラーに署名します。
版を上げるときは [docs/version-update-checklist.md](docs/version-update-checklist.md) に従います。

## キー配置

PC のキーを、C64 で同じ位置にあるキーに割り当てています。判定はキーの刻印ではなく位置(スキャンコード)で行い、JIS と US は区別しません。US キーボードでは £ を入力できず、↑ は End、= は `\` で入力します。

![C64 のキーと、それを入力する PC のキー](docs/keyboard.svg)

エミュレーターの操作:

| キー | 動作 |
|---|---|
| Page Down | `--type` で指定したテキストファイルを打ち込む |
| Delete | 画面の文字を `c64-screen.txt`(`--text-out` で変更)に保存する |
| F9 | ジョイスティックのポートを 2 と 1 で切り替える |
| F10 | リセット |
| F11 | 音の入/切 |
| F12 | 終了 |

ジョイスティックはテンキー(8・4・6・2 と斜めの 7・9・1・3、発射は 0 か Enter)とゲームパッドで操作します。テンキーと 1 台目のゲームパッドは選択中のポート(既定は 2)、2 台目のゲームパッドはもう一方のポートです。

`sigma play.fs --show-keys` で、押したキーのスキャンコードを表示できます。

## 窓を使わない実行

`--headless --frames N` で、窓と速度の調整なしに N フレーム動かします。
`--png` で最後の画面を画像に、`--text-out` で画面の文字をテキストに保存します。

```powershell
sigma play.fs --headless --frames 600 --prg game.prg --png screen.png --text-out screen.txt
```

## 試験

```powershell
.\scripts\test.ps1
```

`tests/` の試験をすべて実行します。ROM が `roms/` に必要です。

## 文書

- [docs/SOURCES.md](docs/SOURCES.md): 移植元、実装の前提、受け付ける ROM
- [docs/PERFORMANCE.md](docs/PERFORMANCE.md): 1 フレームの処理時間
- [docs/PLAN.md](docs/PLAN.md): 開発計画

## ライセンス

本体は [MIT License](LICENSE) です。Sigma 由来の 6502 CPU と SID のコードも MIT License で、表示は `licenses/` にあります。
