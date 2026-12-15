# Noon Launcher

- 独立した Windows 向けアプリ。C# 5 / .NET Framework 4.8 WPF。外部パッケージ、通信、アプリの自動収集、常駐は不要。
- outputs/src の C# と埋め込み XAML が正本。outputs/build.ps1 -Test で単体 EXE を再構築し、work の隔離した架空データで検証する。
- 実行時の登録は outputs/data/library.json。実データを探索、テスト、コミットしない。デモを起動対象に含めない。
- 起動は保存済み ID から毎回検証し、http(s) またはローカルの既存 exe に限定。lnk は引数なしの直接の exe だけを許可。プロセス起動境界はテストで差し替える。
- 日本語 UI を維持。変更時は登録、再読込、編集、絞り込み、拒否条件と画面のレンダリングを検証する。
