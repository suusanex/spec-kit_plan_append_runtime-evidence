# UI Contract: MainViewModel ↔ View バインディング仕様

**Generated**: 2026-02-28  
**Phase**: 1 — 設計  
**Scope**: ViewModel が View（XAML）に公開するデータバインディングとコマンドの契約定義

> WPF アプリケーションの「外部インターフェース」は ViewModel が View に公開するバインディング仕様です。  
> この契約に沿って View（XAML）を実装すれば、ViewModel の内部実装に依存せず、デザイン時のプレビューやテストが独立して行えます。

---

## BindableProperties（バインド可能プロパティ）

| プロパティ名 | 型 | 方向 | 説明 | バリデーション |
|-------------|-----|------|------|----------------|
| `Items` | `ObservableCollection<Item>` | ViewModel → View | 登録済みアイテムの一覧。追加・削除で自動更新 | — |
| `SelectedItem` | `Item?` | 双方向 | 一覧で選択中のアイテム。`null` = 未選択 | — |
| `InputTitle` | `string?` | 双方向 | 入力フォーム: タイトル | `[Required]` 1〜200 文字。`[NotifyDataErrorInfo]` |
| `InputMemo` | `string?` | 双方向 | 入力フォーム: メモ | 任意。最大 1000 文字 |
| `ErrorMessage` | `string?` | ViewModel → View | エラー文字列（空 or null = エラーなし） | — |
| `IsBusy` | `bool` | ViewModel → View | DB 操作中 `true`。ローディングインジケーターのトリガー | — |

---

## Commands（コマンド）

### `AddItemCommand`

| 項目 | 仕様 |
|------|------|
| 型 | `IAsyncRelayCommand` |
| CanExecute | `InputTitle` が 1 文字以上の有効な文字列、かつ `IsBusy == false` |
| 実行内容 | フォーム（`InputTitle`, `InputMemo`）の内容を DB に登録し、`Items` に追加、フォームをクリア |
| 事後状態 | `InputTitle = null`, `InputMemo = null`, `IsBusy = false`, 新アイテムが `Items` 末尾に追加 |
| エラー時 | `ErrorMessage` にメッセージをセット。`IsBusy = false` に戻す |

### `DeleteItemCommand`

| 項目 | 仕様 |
|------|------|
| 型 | `IAsyncRelayCommand` |
| CanExecute | `SelectedItem != null`、かつ `IsBusy == false` |
| 実行内容 | `SelectedItem` の Id で DB からレコードを削除し、`Items` から該当エントリを除去 |
| 事後状態 | `SelectedItem = null`, `IsBusy = false`, 対象アイテムが `Items` から消える |
| エラー時 | `ErrorMessage` にメッセージをセット。`IsBusy = false` に戻す |

---

## View 実装ガイドライン

### 必須バインディング設定

```xml
<!-- タイトル入力 — リアルタイムバリデーションのため PropertyChanged 必須 -->
<TextBox Text="{Binding InputTitle, UpdateSourceTrigger=PropertyChanged,
                ValidatesOnNotifyDataErrors=True}" />

<!-- メモ入力 -->
<TextBox Text="{Binding InputMemo, UpdateSourceTrigger=PropertyChanged}" />

<!-- 一覧表示 -->
<ListView ItemsSource="{Binding Items}"
          SelectedItem="{Binding SelectedItem}" />

<!-- 登録ボタン -->
<Button Content="登録" Command="{Binding AddItemCommand}" />

<!-- 削除ボタン -->
<Button Content="削除" Command="{Binding DeleteItemCommand}" />

<!-- エラーメッセージ（テキストが空の時は非表示） -->
<TextBlock Text="{Binding ErrorMessage}"
           Visibility="{Binding ErrorMessage,
               Converter={StaticResource StringToVisibilityConverter}}" />

<!-- ローディング表示 -->
<ProgressBar IsIndeterminate="{Binding IsBusy}"
             Visibility="{Binding IsBusy,
               Converter={StaticResource BoolToVisibilityConverter}}" />
```

### コードビハインドの制約

- `MainWindow.xaml.cs` のコンストラクタ以外でロジックを記述しない
- `DataContext` の設定はコンストラクタインジェクションで受け取った ViewModel を代入するのみ

```csharp
// OK: コンストラクタインジェクション
public MainWindow(MainViewModel vm)
{
    InitializeComponent();
    DataContext = vm;
}
```

---

## デザイン時データ（Design-Time DataContext）

```xml
<!-- XAML 先頭部 — デザイナー プレビュー用 -->
d:DataContext="{d:DesignInstance Type=vm:MainViewModel, IsDesignTimeCreatable=True}"
```

`MainViewModel` はパラメーターなしコンストラクタを提供し、デザイン時はモックデータを返す（`IsDesignTimeCreatable=True` 対応）。

---

## エラー表示仕様

WPF 標準の `INotifyDataErrorInfo` エラー表示（赤枠）と、`ErrorMessage` プロパティによるインライン文字列表示の 2 系統を使用する。

| エラー種別 | 表示方法 |
|------------|----------|
| 入力バリデーション（必須未入力など） | TextBox 赤枠 + `Validation.ErrorTemplate`（WPF 標準） |
| DB 操作失敗（ファイルロックなど） | `ErrorMessage` プロパティのインラインテキスト |

---

## Item 表示フォーマット（ListView 列）

| 列 | バインドパス | フォーマット |
|----|------------|--------------|
| タイトル | `Title` | そのまま表示 |
| メモ | `Memo` | 表示（空の場合は空白） |
| 登録日時 | `CreatedAt` | `yyyy/MM/dd HH:mm` ローカル時刻 |
