# BindGuard 使い方ガイド

日本語 | **[English](usage-guide.md)**

## インストール

### Analyzer（ゼロコンフィグ、推奨）

```xml
<PackageReference Include="BindGuard.Analyzers" Version="0.0.15" />
```

追加設定不要。XAML ファイルは MSBuild targets により自動登録される。

### ランタイム評価テスト（Windows のみ）

```xml
<PackageReference Include="BindGuard.Wpf" Version="0.0.15" />
<PackageReference Include="BindGuard.Xunit" Version="0.0.15" />
```

---

## Analyzer（BG001–BG005）

Roslyn Analyzer がビルド時に動作する。テストコード不要。診断は IDE の Error List と `dotnet build` 出力に表示される。

### 診断ルール

| ルール | 重大度 | 説明 |
|--------|--------|------|
| BG001 | Warning | バインディングプロパティが ViewModel に存在しない |
| BG002 | Warning | コマンドが ViewModel に存在しない |
| BG003 | Info | 非 VM コンテキストのバインディング（スキップ） |
| BG004 | Info | ViewModel 型が解決できなかった |
| BG005 | Warning | コンバーターリソースが見つからない |

### 動作の仕組み

1. MSBuild targets が `<Page>` と `<ApplicationDefinition>` の全 XAML ファイルを `AdditionalFiles` として自動登録
2. Analyzer が各 XAML をパースし、`{Binding}` 式を抽出、ViewModel 型を解決
3. 各バインディングパスをリフレクションで ViewModel に対して検証
4. 正確な行・列位置で診断を報告

### ViewModel 解決

Analyzer は ViewModel を自動解決する:

1. **DesignInstance** — `d:DataContext="{d:DesignInstance Type=vm:MyViewModel}"` が最優先
2. **命名規約** — フォールバック: `.Views.MyView` → `.ViewModels.MyViewModel`

両方失敗した場合は BG004（Info レベル）が出力され、そのファイルはスキップされる。

---

## ランタイム評価（BindGuardRuntime）

オフスクリーン WPF ウィンドウを生成し、実際にバインディングを評価する。静的解析では検出できない型不一致やコンバーターエラーを捕捉する。

### 基本的な使い方

```csharp
[BindGuardFact]  // STA スレッド + WPF Application コンテキストで実行
public void MyView_NoBindingErrors()
{
    var vm = new MyViewModel();
    BindGuardRuntime.Evaluate<MyView>(vm, scope =>
    {
        scope.AssertNoBindingErrors();
    });
}
```

### 非 STA スレッドからの使用

```csharp
BindGuardRuntime.EvaluateOnSta<MyView>(vm, scope =>
{
    scope.AssertNoBindingErrors();
});
```

### xUnit 属性

| 属性 | 説明 |
|------|------|
| `[BindGuardFact]` | `[Fact]` と同等だが STA スレッド + WPF Application コンテキストで実行 |
| `[BindGuardTheory]` | `[Theory]` と同等だが STA スレッド + WPF Application コンテキストで実行 |

---

## 検証されるもの

| パターン | 例 | 検証内容 |
|---------|-----|---------|
| プロパティバインディング | `{Binding Name}` | ViewModel にプロパティが存在するか |
| ネストパス | `{Binding Navigation.CurrentPath}` | 型チェーンの各セグメントが存在するか |
| コマンドバインディング | `{Binding SaveCommand}` | ICommand プロパティまたは `[RelayCommand]` メソッドが存在するか |
| 空パス | `{Binding}`, `{Binding Path=.}` | DataContext 自体への参照 — 常に valid |
| コンバーター | `Converter={StaticResource MyConv}` | リソースキーが存在し IValueConverter に解決されるか |
| MultiBinding | `<MultiBinding>` の子要素 | 各子 `<Binding>` を個別に検証 |

## 自動スキップされるもの

| パターン | 理由 |
|---------|------|
| DataTemplate / ItemTemplate | DataContext がコレクション要素型になるため |
| DataType 付き DataTemplate | DataType に対して検証される（スキップではない） |
| Style / DataTrigger / MultiDataTrigger | ターゲット型が静的に不明 |
| Setter / GridViewColumn / DataGridColumn | ItemsSource の要素型にバインドされるため |
| ElementName 参照 | 他の UI 要素のプロパティを参照しているため |
| RelativeSource（祖先コンテキスト未登録時） | 祖先の DataContext が不明 |
| TemplateBinding | ControlTemplate 内で DP 間を接続するもの |
| Source= バインディング | 明示的ソースオブジェクト、DataContext ではない |

---

## よくあるパターン

### View 自身の DependencyProperty へのバインディング

```xml
<!-- エラー: CommandBarMessage は ViewModel に存在しない -->
<TextBlock Text="{Binding CommandBarMessage}" />
```

BindGuard はこれを**正しく**エラーとして検出する。明示的ソースで修正:

```xml
<!-- 修正: RelativeSource Self を使う -->
<TextBlock Text="{Binding CommandBarMessage, RelativeSource={RelativeSource Self}}" />

<!-- 修正: ElementName を使う -->
<TextBlock Text="{Binding CommandBarMessage, ElementName=MyUserControl}" />
```

いずれの修正も BindGuard は自動スキップする。

---

## テストプロジェクトの構成例

### ディレクトリ構造

```
MyApp.Tests/
  MyApp.Tests.csproj
  Bindings/
    MainWindowBindingTests.cs
    SettingsViewBindingTests.cs
```

### csproj

```xml
<Project Sdk="Microsoft.NET.Sdk">
  <PropertyGroup>
    <TargetFramework>net9.0-windows</TargetFramework>
    <UseWPF>true</UseWPF>
  </PropertyGroup>

  <ItemGroup>
    <PackageReference Include="BindGuard.Wpf" Version="0.0.15" />
    <PackageReference Include="BindGuard.Xunit" Version="0.0.15" />
    <PackageReference Include="xunit" Version="2.9.3" />
  </ItemGroup>

  <ItemGroup>
    <ProjectReference Include="..\MyApp\MyApp.csproj" />
  </ItemGroup>
</Project>
```

---

## 制限事項

| 制限 | 説明 |
|-----|------|
| DataType なし DataTemplate | コレクション要素の型を静的に解決できない |
| AncestorLevel | 同型の祖先が複数段ある場合、レベル指定を区別できない |
| 動的 DataContext | コードで `DataContext = new Foo()` する場合、XAML 上にヒントがないと型解決できない |
| マージ ResourceDictionary | 外部アセンブリからマージされるリソースは解決されない（同一アセンブリ内リソースは自動処理） |

---

## ドッグフードで判明した知見

### 偽陽性のほとんどは DataTemplate 内

大規模コードベースの初回実行では多数のエラーが出ることがあるが、大半は DataTemplate / ItemTemplate / Style 内のバインディング。これらは自動スキップするため、初回から精度の高い結果が得られる。

### 残るエラーは設計改善ポイント

BindGuard が検出してスキップしないエラーは、多くの場合 WPF 側の設計として改善すべき箇所:

- **View 自身の DP への暗黙的バインディング** → `RelativeSource Self` を明示すべき
- **プロパティ名のタイポ** → そのまま修正
- **リネーム漏れ** → そのまま修正

### Analyzer だけで十分なケースが多い

Analyzer だけで最も頻度の高い問題（プロパティ名の不一致）を検出できる。ランタイム評価は型不一致やコンバーターエラーの検出に有用だが、セットアップコストが高い。まず Analyzer から始めることを推奨。
