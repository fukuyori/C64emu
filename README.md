# Sigma C64

Sigma(FORTH/Σ)で書いた Commodore 64 のエミュレータです。開発中で、まだ起動できません。

- 開発計画: [docs/PLAN.md](docs/PLAN.md)
- 対象: PAL(既定)と NTSC の C64、PRG の直接ロード
- ROM は同梱しません。KERNAL 901227-03、BASIC 901226-01、CHARGEN 901225-01 を利用者が用意します。

## キー配置

PC のキーを、C64 で同じ位置にあるキーに割り当てています。判定はキーの刻印ではなく位置(スキャンコード)で行い、JIS と US は区別しません。US キーボードでは £ を入力できず、↑ は End、= は `\` で入力します。

![C64 のキーと、それを入力する PC のキー](docs/keyboard.svg)

エミュレーターの操作:

| キー | 動作 |
|---|---|
| Page Down | `--type` で指定したテキストファイルを打ち込む |
| Delete | 画面の文字を `c64-screen.txt`(`--text-out` で変更)に保存する |
| F10 | リセット |
| F11 | 音の入/切 |
| F12 | 終了 |

`sigma play.fs --show-keys` で、押したキーのスキャンコードを表示できます。

## ライセンス

本体は [MIT License](LICENSE) です。Sigma 由来の 6502 CPU と SID のコードも MIT License で、表示は `licenses/` にあります。
