# Laboratory Activity 5 Test Execution Record

Environment date: 2026-12-03 (Asia/Manila). Repository: `lab5-evidence`. The final automated acceptance transcripts report T01-T06 and T08 passing against the disposable PostgreSQL database. T07 was exercised in the desktop app and is documented with screenshots below. The transcripts are retained in `docs/lab5-evidence/`; earlier runs remain there as execution history.

## Test summary

| Test | Result | Observation / evidence |
|---|---|---|
| T01 | Passed | Independent API reads, response validation, database snapshots, and restart/read checks are recorded in [transcript-20261203-0737.md](lab5-evidence/transcript-20261203-0737.md). |
| T02 | Passed | Student registration, edits, eligibility behavior, persistence, and database readbacks are recorded in the final T01-T06 transcript. |
| T03 | Passed | Equipment registration/editing, protected fields, persistence, and database readbacks are recorded in the final T01-T06 transcript. |
| T04 | Passed | Single borrow, rejected requests, return, repeat-return behavior, and restart persistence are recorded in the final T01-T06 transcript. |
| T05 | Passed | Multi-item checkout limits, invalid requests, forced database failure, safe 500 response, rollback readbacks, and trigger cleanup are recorded in the final T01-T06 transcript. |
| T06 | Passed | History, search, filtering, sorting, and database readbacks are recorded in the final T01-T06 transcript. |
| T07 | Completed; UI evidence captured | Screenshots show student and equipment management, single borrow and return, multi-item checkout, histories, and a student created with a separate HTTP request then displayed by the app. See the `T07-*.png` files in `docs/lab5-evidence/`. |
| T08 | Passed | API-unreachable behavior, safe server/database error, and recovery checks are recorded in [transcript-20261203-0748.md](lab5-evidence/transcript-20261203-0748.md). UI evidence is in `T08-api-unreachable.png` and `T08-recovered.png`. |

The December 3 transcripts are the final automated runs after the desktop workflow fixes. The December 2 transcripts are retained as earlier run history.

## T07 code and dependency walkthrough

The Avalonia Desktop project references Domain, Application, Contracts, and Client; it does not reference Infrastructure, EF Core, Npgsql, or a database context. The Client project provides asynchronous HTTP calls to the API. The API project composes the application and Infrastructure/database services. Relevant project files are `src/EquipmentBorrowing.Desktop/EquipmentBorrowing.Desktop.csproj`, `src/EquipmentBorrowing.Client/EquipmentBorrowing.Client.csproj`, and `src/EquipmentBorrowing.Api/EquipmentBorrowing.Api.csproj`. The independent-create screenshots show the API response in PowerShell and the created student in the app after its data reload.

## Build and protocol checks

These checks are separate from T01-T08. The restore and initial build/protocol checks were recorded during project setup; the clean-database migration check below was completed after the final acceptance run.

| Check | Observed result |
|---|---|
| `dotnet restore EquipmentBorrowing.slnx --force -p:RestoreUseStaticGraphEvaluation=true -p:NuGetAudit=false -v minimal` | Passed during project setup. |
| `dotnet build EquipmentBorrowing.slnx --no-restore -m:1 -nodeReuse:false` | Passed, 0 warnings and 0 errors during project setup. |
| Existing console borrowing demonstration | Passed during project setup; borrow made equipment unavailable, return made it available, and repeated/missing returns were rejected. |
| `GET /openapi/v1.json` | Returned parseable OpenAPI 3.1 JSON and all 16 API operation IDs. |
| README EF migration command | First attempt exposed the missing EF Core Design reference in the API startup project. After adding a private 10.0.12 reference, `dotnet ef database update --project src/EquipmentBorrowing.Infrastructure --startup-project src/EquipmentBorrowing.Api` succeeded on the new empty database `equipment_borrowing_lab5_migration_check_003130a`; the initial PostgreSQL migration was applied. |
| Unknown route / wrong method | Returned 404 / 405 with safe JSON errors. |
| Malformed JSON on POST | After deferring database service resolution until body validation, retest returned 400. |
| Database-backed GET with connection string unset | Returned a safe 500 JSON response, distinct from an unreachable API. |

No database credentials or connection strings are included in this record.
