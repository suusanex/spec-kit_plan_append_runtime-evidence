# Implementation Plan: WPF+MVVM Toolkit SQLite 最小サンプルアプリ

**Branch**: `001-wpf-mvvm-sqlite-sample` | **Date**: 2026-02-28 | **Spec**: [spec.md](spec.md)  
**Input**: Feature specification from `/specs/001-wpf-mvvm-sqlite-sample/spec.md`

## Summary

WPF + CommunityToolkit.Mvvm + Dapper/SQLite を用いた Windows デスクトップアプリの最小サンプル。1 画面でアイテム（タイトル・メモ）の登録・一覧表示・削除が行えるシンプルな CRUD アプリを、View / ViewModel / Repository の 3 層に責務を分離した設計で実装する。DB は `%APPDATA%\WpfSqliteSample\data.db` に永続化する。

## Technical Context

**Language/Version**: C# 12 / .NET 8.0-windows  
**Primary Dependencies**: CommunityToolkit.Mvvm 8.x, Microsoft.Data.Sqlite, Dapper, Microsoft.Extensions.DependencyInjection  
**Storage**: SQLite（ローカルファイル: `%APPDATA%\WpfSqliteSample\data.db`）  
**Testing**: xUnit（ユニットテスト: ViewModel + Repository; in-memory SQLite でリポジトリテスト）  
**Target Platform**: Windows 10 / 11 デスクトップ（WPF）  
**Project Type**: desktop-app  
**Performance Goals**: 数百件のレコードに対して体感遅延なし（UI 応答 < 200ms 主観）  
**Constraints**: 単一ユーザー・単一インスタンス。オフライン専用。認証不要  
**Scale/Scope**: 1 プロジェクト、1 画面、1 エンティティ（Item）

## Constitution Check

*GATE: Must pass before Phase 0 research. Re-check after Phase 1 design.*

> constitution.md が未作成のため、汎用ベストプラクティスに基づく自己評価を適用する。

| チェック項目 | 結果 | 備考 |
|-------------|------|------|
| 責務の分離（画面 / ViewModel / データ層） | ✅ PASS | View / MainViewModel / IItemRepository の 3 層分離を採用 |
| 単一責任原則（各クラスの役割が 1 つ） | ✅ PASS | 各層のクラスが単一責務に限定されている |
| 不必要な複雑さを導入しない（YAGNI） | ✅ PASS | 更新（Update）機能は意図的にスコープ外。EF Core は採用しない |
| テスト可能な設計（インターフェースで疎結合） | ✅ PASS | `IItemRepository` インターフェースにより ViewModel のユニットテストで DB モック置換が可能 |
| 外部インターフェース契約の定義 | ✅ PASS | `contracts/viewmodel-contract.md` で ViewModel ↔ View バインディング仕様を定義 |

**Constitution Check: ALL PASS ✅**（Phase 0 研究開始可、Phase 1 設計後も違反なし）

## Project Structure

### Documentation (this feature)

```text
specs/001-wpf-mvvm-sqlite-sample/
├── plan.md                          # このファイル
├── spec.md                          # 機能仕様書
├── research.md                      # Phase 0: 技術調査結果
├── data-model.md                    # Phase 1: データモデル定義
├── quickstart.md                    # Phase 1: 開発者向け最短セットアップ手順
├── contracts/
│   └── viewmodel-contract.md        # Phase 1: ViewModel ↔ View バインディング契約
├── checklists/
│   └── requirements.md              # 仕様書品質チェックリスト
└── tasks.md                         # Phase 2 output (/speckit.tasks コマンド - このコマンドでは未作成)
```

### Source Code (repository root)

```text
WpfSqliteSample/                     # .NET 8 WPF プロジェクト
├── App.xaml                         # Application リソース定義（StartupUri 削除済み）
├── App.xaml.cs                      # DI コンテナ構築 + OnStartup で MainWindow を起動
├── Models/
│   └── Item.cs                      # POCO エンティティ（Id, Title, Memo, CreatedAt）
├── Repositories/
│   ├── IItemRepository.cs           # インターフェース（GetAllAsync, AddAsync, DeleteAsync）
│   └── SqliteItemRepository.cs      # Dapper + Microsoft.Data.Sqlite 実装 + テーブル初期化
├── ViewModels/
│   └── MainViewModel.cs             # ObservableValidator 派生。[ObservableProperty][RelayCommand]
└── Views/
    ├── MainWindow.xaml              # 単一画面 UI（フォーム + ListView + ボタン）
    └── MainWindow.xaml.cs           # コンストラクタインジェクションで DataContext を設定するのみ

WpfSqliteSample.Tests/              # xUnit テストプロジェクト（オプション）
├── ViewModels/
│   └── MainViewModelTests.cs        # IItemRepository をモックして ViewModel を単体テスト
└── Repositories/
    └── SqliteItemRepositoryTests.cs # インメモリ SQLite で Repository を統合テスト
```

**Structure Decision**: WPF 単一プロジェクト（Option 1 相当）を採用。テストプロジェクトは別プロジェクトとして分離する（本体コードと混在させない）。

## Complexity Tracking

> **Constitution の違反なし — このセクションへの記入は不要**

（参考）Repository パターンの採用は「シンプルさの犠牲」ではなく、`FR-010`「責務の分離」要件を満たすために必要な最低限の設計であり、`IItemRepository` により ViewModel のユニットテストが ViewModel のロジックのみに集中できる直接的な利益がある。

## Research Findings Summary

詳細は [research.md](research.md) を参照。主要な決定事項:

| テーマ | 決定 |
|--------|------|
| DB アクセス | Dapper + Microsoft.Data.Sqlite（Raw ADO.NET より簡潔、EF Core よりシンプル） |
| DI パターン | `Microsoft.Extensions.DependencyInjection` を `App.xaml.cs` で構築 |
| バリデーション | `ObservableValidator` + `[NotifyDataErrorInfo]` + `[Required]` |
| DB ファイルパス | `%APPDATA%\WpfSqliteSample\data.db` |
| DB 初期化 | `SqliteItemRepository` コンストラクタで `CREATE TABLE IF NOT EXISTS` |
| 非同期 | ViewModel コマンドは `ConfigureAwait` 省略、Repository は `ConfigureAwait(false)` |

## Design Artifacts

| 成果物 | 場所 | 内容 |
|--------|------|------|
| データモデル | [data-model.md](data-model.md) | Item エンティティ、SQLite テーブル定義、ViewModel 状態、Repository インターフェース |
| UI 契約 | [contracts/viewmodel-contract.md](contracts/viewmodel-contract.md) | バインドプロパティ一覧、コマンド仕様、XAML バインディング例 |
| 開発手順 | [quickstart.md](quickstart.md) | プロジェクト作成〜実行確認の最短手順 |

## Phase 2 Preview（/speckit.tasks で生成予定）

以下のタスクに分解される想定（参考）:

1. `[T-01]` プロジェクト作成・NuGet パッケージ追加
2. `[T-02]` `Item.cs` モデル実装
3. `[T-03]` `IItemRepository` インターフェース定義
4. `[T-04]` `SqliteItemRepository` 実装（Dapper + DB 初期化）
5. `[T-05]` `MainViewModel` 実装（ObservableValidator + AddItemCommand + DeleteItemCommand）
6. `[T-06]` `App.xaml.cs` DI コンテナ構築 + 起動制御
7. `[T-07]` `MainWindow.xaml` UI 実装（フォーム + ListView + ボタン + エラー表示）
8. `[T-08]` 動作確認（登録→一覧表示→削除→再起動永続化確認）
