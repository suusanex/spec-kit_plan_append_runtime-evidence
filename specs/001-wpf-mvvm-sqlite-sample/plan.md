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

## Granularity

- このPlanで扱うC4レベル: Container + Component
- このPlanで扱わない粒度: Class / Method
- 目的: 実装レビュー時に「どの層まで設計済みか」を明確化し、タスクへの分解漏れを防ぐ

## C4 Vocabulary

| ID | 種別 | 正式名 | 役割（1行） | 住所（実装の場所） | 主要IF/依存 | Alias |
|---|---|---|---|---|---|---|
| U-MainWindow | UI | Main Window | 入力・一覧表示・操作トリガ | WpfSqliteSample/Views/MainWindow.xaml | Binding, ICommand | View |
| C-MainViewModel | Component | Main ViewModel | 状態管理、入力検証、操作制御 | WpfSqliteSample/ViewModels/MainViewModel.cs | CommunityToolkit.Mvvm | VM |
| R-ItemRepository | Component | Item Repository | SQLiteへの読み書き | WpfSqliteSample/Repositories/SqliteItemRepository.cs | Dapper, SQLite | Repo |
| D-SqliteFile | Data | SQLite File DB | 永続データ保存 | %APPDATA%/WpfSqliteSample/data.db | SQLite | DB |

## Scenario Ledger

| Scenario ID | 目的/価値（1行） | Given | When | Then | 参加者（Vocabulary ID） | 入出力/メッセージ | 例外・タイムアウト・リトライ | 観測点 | 参照 |
|---|---|---|---|---|---|---|---|---|---|
| S-010 | 新規登録フロー成立 | フォーム入力可能 | 登録ボタン押下 | DB保存 + 一覧反映 + フォームクリア | U-MainWindow, C-MainViewModel, R-ItemRepository, D-SqliteFile | AddItemCommand, INSERT | 失敗系はS-011/S-040 | item_add_ok | FR-001, FR-002, FR-003, FR-008 |
| S-011 | 必須入力エラー遮断 | タイトル未入力 | 登録ボタン押下 | 保存されずエラー表示 | U-MainWindow, C-MainViewModel | ValidateAllProperties | DBアクセスしない | validation_error_count | FR-007 |
| S-020 | 再起動後の永続化確認 | 既存データあり/なし | アプリ起動 | DB初期化 + 一覧表示 | U-MainWindow, C-MainViewModel, R-ItemRepository, D-SqliteFile | GetAllAsync, SELECT | DB未存在は自動初期化 | app_startup_ms | FR-004, FR-009 |
| S-030 | 削除フロー成立 | アイテム選択済み | 削除ボタン押下 | DB削除 + 一覧除去 | U-MainWindow, C-MainViewModel, R-ItemRepository, D-SqliteFile | DeleteItemCommand, DELETE | 未選択は実行抑止 | item_delete_ok, item_delete_blocked | FR-005, FR-006 |
| S-040 | DB障害時の継続性 | DB一時障害 | 登録/削除操作 | エラー表示 + 再試行可能 | U-MainWindow, C-MainViewModel, R-ItemRepository, D-SqliteFile | 例外伝播, ErrorMessage | 自動リトライなし、ユーザー再試行 | item_op_error_count | Edge Cases, SC-004 |

補足: シーケンス詳細とComponent-Step対応は [runtime-evidence.md](runtime-evidence.md) を正本とする。

## Mapping

| Vocabulary ID | 実装の住所（具体） | 主なエントリポイント | テスト観点（最小） |
|---|---|---|---|
| U-MainWindow | WpfSqliteSample/Views/MainWindow.xaml | MainWindow | バインディング成立、ボタン活性制御 |
| C-MainViewModel | WpfSqliteSample/ViewModels/MainViewModel.cs | AddItemCommand / DeleteItemCommand | 入力検証、状態遷移、例外時IsBusy復帰 |
| R-ItemRepository | WpfSqliteSample/Repositories/SqliteItemRepository.cs | GetAllAsync / AddAsync / DeleteAsync | CRUD結果、初期化SQL実行、例外伝播 |
| D-SqliteFile | %APPDATA%/WpfSqliteSample/data.db | SQLiteファイル | 初回作成、再起動後の永続性 |

## Coverage Checklist

| ID | チェック | 判定 | 根拠 |
|---|---|---|---|
| A1 | Plan内の箱はすべてVocabularyに存在する | Yes | U/C/R/Dの4要素で統一 |
| A2 | 各箱に役割と住所がある | Yes | C4 Vocabulary表 |
| B1 | 要件をScenarioへ逆引きできる | Yes | Scenario Ledgerの参照列 |
| B2 | 例外/タイムアウト方針がある | Yes | S-011, S-040 |
| B3 | 運用シナリオ（起動時）を含む | Yes | S-020 |
| C1 | 参加者の住所が埋まっている | Yes | Mapping表 |
| C2 | Scenario→Vocabulary→住所が追跡できる | Yes | Scenario Ledger + Mapping |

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
| 実行時エビデンス | [runtime-evidence.md](runtime-evidence.md) | シナリオ別シーケンス + Component-Step + Scenario Ledger |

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
