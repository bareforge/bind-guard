# Pane Usage Guide

## 基本的な使い方

### Mode 1: 静的解析テスト

```csharp
using Pane;
using Xunit;

public class MyViewBindingTests
{
    [Fact]
    public void MyView_AllBindingsValid()
    {
        PaneAssert.ForXaml("Views/MyView.xaml")
            .WithViewModel<MyViewModel>()
            .Verify();
    }
}
```

### XAMLファイルのパス

テストプロジェクトの `.csproj` でXAMLファイルを出力ディレクトリにコピーする設定が必要です:

```xml
<ItemGroup>
  <!-- WPFプロジェクトではPage扱いを外す -->
  <Page Remove="TestFixtures\**\*.xaml" />
  <Content Include="TestFixtures\**\*.xaml">
    <CopyToOutputDirectory>PreserveNewest</CopyToOutputDirectory>
  </Content>
</ItemGroup>
```

または、テスト対象のXAMLが別プロジェクトにある場合は絶対パスで指定します:

```csharp
PaneAssert.ForXaml(@"E:\MyProject\Views\MyView.xaml")
    .WithViewModel<MyViewModel>()
    .Verify();
```

---

## 検証されるもの・されないもの

### 検証される

| パターン | 例 | 検証内容 |
|---------|-----|---------|
| プロパティバインディング | `{Binding Name}` | VMにNameプロパティが存在するか |
| ネストパス | `{Binding Navigation.CurrentPath}` | 各セグメントが存在するか |
| コマンドバインディング | `{Binding SaveCommand}` | ICommand型プロパティまたは[RelayCommand]メソッドが存在するか |
| 空パス | `{Binding}`, `{Binding Path=.}` | DataContext自体への参照 → 常にvalid |

### 自動スキップされる（検証対象外）

| パターン | 理由 |
|---------|------|
| `DataTemplate` / `ItemTemplate` 内 | DataContextがVMではなくコレクション要素型になるため |
| `Style` / `Setter` 内 | ターゲット型が静的に不明 |
| `GridViewColumn` / `DataGridColumn` 内 | ItemsSourceの要素型にバインドされるため |
| `ElementName` 参照 | 他のUI要素のプロパティを参照しているため |
| `RelativeSource` (祖先コンテキスト未登録時) | 祖先のDataContextが不明 |
| `TemplateBinding` | ControlTemplate内でDP間を接続するもの |

### 正しく検出される（修正が必要なケース）

| パターン | 説明 |
|---------|------|
| VMに存在しないプロパティ | `{Binding Naem}` のようなタイポ |
| リネーム後の不一致 | VMプロパティをリネームしたがXAMLを更新し忘れた |
| View自身のDPへのバインディング | コードビハインドで定義したDependencyPropertyに `{Binding MyDP}` で直接バインド → VMに無いためエラーになる |

---

## よくあるパターンと対処法

### View自身のDependencyPropertyへのバインディング

```xml
<!-- NG: VMに CommandBarMessage は無い -->
<TextBlock Text="{Binding CommandBarMessage}" />
```

これはPaneが**正しく**検出するエラーです。WPF的には以下のいずれかで修正すべきです:

```xml
<!-- 修正案1: RelativeSource Self を使う -->
<TextBlock Text="{Binding CommandBarMessage, RelativeSource={RelativeSource Self}}" />

<!-- 修正案2: ElementName を使う -->
<TextBlock Text="{Binding CommandBarMessage, ElementName=MyUserControl}" />
```

いずれの修正もPaneはスキップ対象として扱うため、エラーは解消されます。

### 祖先のDataContextを参照するバインディング

```xml
<!-- ItemTemplate内から親UserControlのVMコマンドを呼ぶ -->
<Button Command="{Binding DataContext.DeleteCommand,
        RelativeSource={RelativeSource AncestorType=UserControl}}" />
```

祖先VM型を登録することで検証可能です:

```csharp
PaneAssert.ForXaml("Views/MyListView.xaml")
    .WithViewModel<MyListViewModel>()
    .WithAncestorContext<UserControl, MyListViewModel>()
    .Verify();
```

### 複数のアセンブリからVM型を解決する

テスト対象のVMが別アセンブリにある場合:

```csharp
// アセンブリを明示的にロード
var vmAssembly = Assembly.LoadFrom("path/to/MyApp.dll");

XamlAnalyzer.ForXaml("Views/MyView.xaml")
    .ResolveViewModel(vmAssembly)
    .Analyze();
```

---

## テストプロジェクトの構成例

```
MyApp.Tests/
  MyApp.Tests.csproj
  Bindings/
    MainWindowBindingTests.cs
    SettingsViewBindingTests.cs
    ...
```

### csproj 設定

```xml
<Project Sdk="Microsoft.NET.Sdk">
  <PropertyGroup>
    <TargetFramework>net10.0-windows</TargetFramework>
    <UseWPF>true</UseWPF>
  </PropertyGroup>

  <ItemGroup>
    <PackageReference Include="Pane.Core" Version="0.0.9" />
    <PackageReference Include="xunit" Version="2.9.3" />
    <!-- Mode 2 を使う場合は追加 -->
    <!-- <PackageReference Include="Pane.Wpf" Version="0.0.9" /> -->
    <!-- <PackageReference Include="Pane.Xunit" Version="0.0.9" /> -->
  </ItemGroup>

  <ItemGroup>
    <!-- テスト対象プロジェクトを参照 -->
    <ProjectReference Include="..\MyApp\MyApp.csproj" />
  </ItemGroup>
</Project>
```

---

## ドッグフードで判明した知見

### 偽陽性のほとんどはDataTemplate内

初回実行では約100件のエラーが出ることがありますが、大半は `DataTemplate` / `ItemTemplate` / `Style` 内のバインディングです。v0.0.9以降はこれらを自動スキップするため、初回から精度の高い結果が得られます。

### 残るエラーはWPF設計の改善ポイント

Paneが検出してスキップしないエラーは、多くの場合WPF側の設計として改善すべき箇所です:

- **View自身のDPへの暗黙的バインディング** → `RelativeSource Self` を明示すべき
- **VMプロパティのタイポ** → そのまま修正
- **リネーム漏れ** → そのまま修正

### Mode 1だけで十分なケースが多い

静的解析（Mode 1）だけで「プロパティ名の存在確認」という最も頻度の高い問題を検出できます。Mode 2（ランタイム評価）は型不一致やコンバーターエラーの検出に有用ですが、セットアップコストが高いため、まずMode 1から始めることを推奨します。

---

## 制限事項

| 制限 | 説明 |
|-----|------|
| DataTemplate内は検証不可 | コレクション要素の型を静的に解決できないため |
| `AncestorLevel` 未対応 | 同型の祖先が複数段ある場合、レベル指定を区別できない |
| 動的DataContext | コードで `DataContext = new Foo()` する場合、XAML上にヒントがないと型解決できない |
| Merged ResourceDictionary | App.xamlからマージされるリソース辞書のコンバーターは `WithResources()` で明示指定が必要 |
