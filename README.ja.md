# BindGuard — WPF バインディング検証ツールキット

日本語 | **[English](README.md)**

WPF のデータバインディングはサイレントに壊れる。BindGuard はそれをビルド時に検出する。

## 課題

```
ViewModel のプロパティを Name → DisplayName にリネーム
  → ビルド成功
  → テスト成功
  → デプロイ
  → ユーザー報告「名前が表示されない」
```

WPF の `{Binding}` 式はコンパイラに検査されない。タイポ、リネーム、プロパティ削除 — いずれもビルドは通る。壊れたバインディングは実行時にサイレントに失敗し、UI が空になるだけ。

## 解決策

```
ViewModel のプロパティを Name → DisplayName にリネーム
  → dotnet build で BG001 警告
  → XAML を修正
  → 完了
```

BindGuard は XAML 内の `{Binding}` 式をパースし、ViewModel 型のプロパティをリフレクションで検証する。DataTemplate・Style 等の非 VM コンテキストは自動スキップ。**偽陽性率 0%**（実プロジェクト 73 XAML / 8 機能モジュールで実証済み）。

## クイックスタート: Analyzer（ゼロコンフィグ）

NuGet パッケージを追加するだけ。テストコード不要。

```xml
<PackageReference Include="BindGuard.Analyzers" Version="0.0.15" />
```

ビルドすると IDE の Error List と `dotnet build` 出力に診断が表示される:

| ルール | 重大度 | 説明 |
|--------|--------|------|
| BG001 | Warning | バインディングプロパティが ViewModel に存在しない |
| BG002 | Warning | コマンドが ViewModel に存在しない |
| BG003 | Info | 非 VM コンテキストのバインディング（スキップ） |
| BG004 | Info | ViewModel 型が解決できなかった |
| BG005 | Warning | コンバーターリソースが見つからない |

ViewModel の解決は自動:
1. `d:DesignInstance` があればそれを使用
2. なければ命名規約で解決（`Views/FooView.xaml` → `ViewModels.FooViewModel`）

## ランタイム評価（Windows のみ）

オフスクリーンウィンドウで実際にバインディングを評価し、型不一致やコンバーターエラーも検出:

```csharp
[BindGuardFact]
public void MyView_NoBindingErrors()
{
    var vm = new MyViewModel();
    BindGuardRuntime.Evaluate<MyView>(vm, scope =>
    {
        scope.AssertNoBindingErrors();
    });
}
```

```xml
<PackageReference Include="BindGuard.Wpf" Version="0.0.15" />
<PackageReference Include="BindGuard.Xunit" Version="0.0.15" />
```

## パッケージ

| パッケージ | 説明 |
|-----------|------|
| `BindGuard.Analyzers` | Roslyn Analyzer。ビルド時診断（BG001–005）。ゼロコンフィグ。 |
| `BindGuard.Wpf` | ランタイム評価。Windows + WPF 必須。 |
| `BindGuard.Xunit` | xUnit 統合（`[BindGuardFact]`, `[BindGuardTheory]`）。 |

## 既存手段との比較

| ツール | バインディングエラー検出 | タイミング | CI | コスト |
|--------|------------------------|-----------|-----|--------|
| VS Output ウィンドウ | 実行時のみ、見落としやすい | デバッグ時 | No | 無料 |
| Snoop / WPF Inspector | デバッグ中に調査可能 | デバッグ時 | No | 無料 |
| ReSharper / Rider | 部分的なプロパティ検査 | 編集時 | No | 有料 |
| **BindGuard Analyzer** | **全 XAML をビルド時に検査** | **ビルド時** | **Yes** | **無料** |

## 検証されるもの

- プロパティバインディング（`{Binding Name}`）
- ネストパス（`{Binding Navigation.CurrentPath}`）
- コマンド（`{Binding SaveCommand}`、`[RelayCommand]` 対応）
- コンバーター（`Converter={StaticResource ...}` の存在確認）
- MultiBinding の子バインディング

## 自動スキップされるもの

DataTemplate・Style・Setter・GridViewColumn・DataGridColumn 内のバインディング、ElementName 参照、TemplateBinding など、ViewModel 以外のコンテキストは自動的にスキップされる。

詳細は [Usage Guide](docs/usage-guide.md) を参照。

## ライセンス

MIT
