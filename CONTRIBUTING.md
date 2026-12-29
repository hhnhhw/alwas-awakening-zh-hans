# Contributing

Please do not commit extracted game files, local build output, user saves, screenshots containing personal data, or test logs. The repository deliberately contains only original/community patch code and the source translation table.

## Translation changes

- Edit `text/zh-Hans.txt` as UTF-8.
- Preserve entry keys and in-game control tokens `*`, `|`, and trailing `£` exactly.
- Keep puzzle-critical English letters unchanged.
- Check simplified-character coverage against `fonts/misaki_gothic_2nd.bdf` plus `fonts/zh-Hans-extra.bdf`.

## License handling

Code is MIT-licensed. Keep each bundled font's own notices and license intact. Do not remove the upstream I-love-rings copyright notice from the MIT license.
