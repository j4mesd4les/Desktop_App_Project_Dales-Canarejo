# Laboratory Activity 6 Test Execution Record

Fixed test date D: **2026-12-04** (Asia/Manila). Baseline: `lab5-submitted` at `a247df4`. Final submission revision: `lab6-submitted`. Test project: `tests/EquipmentBorrowing.ApiTests/EquipmentBorrowing.ApiTests.csproj`.

## Environment and reproducible execution

The suite sends real HTTP requests to the ASP.NET Core API and verifies PostgreSQL state with Npgsql. The API and test process must use the same dedicated `equipment_borrowing_lab6_test` database. Every scenario resets deterministic S1–S4/E1–E7 fixture data; the tests verify the database name before writing. Fresh Npgsql connections are used for persisted-state snapshots. Do not use the Lab 5 or personal database.

Set `LAB6_TEST_DATE=2026-12-04` in both the API and test PowerShell windows. The API receives a fixed `IBusinessClock`; fixture SQL uses the same D parameter instead of `CURRENT_DATE`. Without this variable, normal system-local date behavior applies.

```powershell
# API window, from repository root
$env:EQUIPMENTBORROWING_CONNECTION_STRING = "Host=localhost;Port=5432;Database=equipment_borrowing_lab6_test;Username=postgres;Password=YOUR_LOCAL_PASSWORD"
$env:LAB6_TEST_DATE = "2026-12-04"
dotnet run --project src/EquipmentBorrowing.Api
```

```powershell
# Test window, from repository root
$env:LAB6_API_BASE_URL = "http://localhost:5080/"
$env:LAB6_TEST_CONNECTION_STRING = "Host=localhost;Port=5432;Database=equipment_borrowing_lab6_test;Username=postgres;Password=YOUR_LOCAL_PASSWORD"
$env:LAB6_TEST_DATE = "2026-12-04"
dotnet test tests/EquipmentBorrowing.ApiTests/EquipmentBorrowing.ApiTests.csproj
```

The API must be stopped and restarted after changing its source so the running process uses the fixed clock. The current fixed-date revision built with **0 warnings and 0 errors**, then the full integration suite passed **22 passed, 0 failed, 0 skipped**. Raw test output is saved at [`lab6-evidence/lab6-fixed-date-test-run.txt`](lab6-evidence/lab6-fixed-date-test-run.txt). The earlier checkpoint `cf35876` run also passed 22/22; focused E08 passed 1/1 before this change.

## Defect and retest record

| Case | Expected | Observed | Diagnosis and correction | Retest/evidence |
|---|---|---|---|---|
| E06 assertion mismatch | Duplicate identifier update has expected error code `conflict` | HTTP 409 with code `duplicate_identifier` | Test expectation mismatch; API matched the duplicate-identifier contract. Updated the assertion to expect `duplicate_identifier`. No application behavior was changed for this finding. | E06 passed in the subsequent full 20/20 run and both later 22/22 runs. Method: `TC6_E06_Optional_fields_clear_and_invalid_protected_edits_leave_rows_unchanged`. Latest full output: `lab6-evidence/lab6-fixed-date-test-run.txt`. |
| E07 assertion mismatch | Client error contains the test's expected unknown-outcome wording | Client returned code `outcome_unknown` with refresh-before-retry guidance | Test expectation mismatch; updated assertion to match actual unknown-outcome behavior and no automatic retry. No application behavior was changed for this finding. | Full suite reached 21/21, then 22/22 on `cf35876`, and latest 22/22 on the fixed-date revision. Method: `TC6_E07_Transport_server_error_and_lost_acknowledgement_are_distinct_and_not_retried`. Latest full output: `lab6-evidence/lab6-fixed-date-test-run.txt`. |

These were test assertion defects, not confirmed application defects. The full current-revision rerun after clock injection passed all 22 objectives.

## Automated objectives

| Objective | Actual xUnit test method | Current revision result |
|---|---|---|
| TC6-U01 | `TC6_U01_Catalog_returns_seeded_equipment_and_empty_catalog_without_writes` | Passed |
| TC6-U02 | `TC6_U02_Available_filter_includes_only_available_items_and_handles_none_available` | Passed |
| TC6-U03 | `TC6_U03_Single_borrowing_returns_location_and_persists_active_record` | Passed |
| TC6-U04 | `TC6_U04_Active_borrowings_return_exact_active_records_and_related_names` | Passed |
| TC6-U05 | `TC6_U05_Return_preserves_history_and_rejects_repeat_without_changes` | Passed |
| TC6-U06 | `TC6_U06_Multi_item_checkout_creates_both_records_and_updates_both_items` | Passed |
| TC6-U07 | `TC6_U07_Student_history_returns_active_returned_empty_and_missing_results` | Passed |
| TC6-U08 | `TC6_U08_Equipment_history_returns_related_active_returned_empty_and_missing_results` | Passed |
| TC6-U09 | `TC6_U09_Search_filters_sorting_combination_reset_and_ties_are_deterministic` | Passed |
| TC6-U12 | `TC6_U12_Register_student_returns_location_defaults_and_durable_row` | Passed |
| TC6-U13 | `TC6_U13_Update_student_keeps_identity_and_borrowing_relationships` | Passed |
| TC6-U14 | `TC6_U14_Eligibility_restriction_return_reenable_and_issue_follow_rules` | Passed |
| TC6-U15 | `TC6_U15_Register_equipment_returns_location_available_default_and_rejects_duplicate` | Passed |
| TC6-U16 | `TC6_U16_Update_equipment_preserves_availability_and_borrowing_history` | Passed |
| TC6-E01 | `TC6_E01_Normalized_identifiers_reject_api_and_direct_database_duplicates` | Passed |
| TC6-E02 | `TC6_E02_Borrowing_limits_allow_exact_boundary_and_reject_over_limit_atomically` | Passed |
| TC6-E03 | `TC6_E03_Protocol_and_business_errors_have_safe_responses_and_no_database_writes` | Passed |
| TC6-E04 | `TC6_E04_Postgres_failure_after_insert_returns_safe_500_and_rolls_back_checkout` | Passed |
| TC6-E05 | `TC6_E05_Stale_checkout_conflicts_and_database_blocks_second_active_equipment_row` | Passed |
| TC6-E06 | `TC6_E06_Optional_fields_clear_and_invalid_protected_edits_leave_rows_unchanged` | Passed |
| TC6-E07 | `TC6_E07_Transport_server_error_and_lost_acknowledgement_are_distinct_and_not_retried` | Passed |
| TC6-E08 | `TC6_E08_Creates_borrowing_and_return_persist_across_fresh_connections` | Passed |

All 22 objectives above passed on the fixed-date current revision. The concise console output is retained in the evidence folder.

## Manual checks and evidence

| Check | Expected/observed result and evidence |
|---|---|
| MA6-01 — API delay, failure, recovery | Expected: loading without blocking the desktop, clear unreachable feedback, and recovery. User reports the desktop remained responsive during the delay. Screenshots show loading (`lab6-evidence/MA6-01-delayed.png`), API unavailable (`MA6-01-api-offline.png`), and recovery (`MA6-01-recovered.png`). Responsiveness is the user's direct observation; no screenshot captured an interaction during loading. |
| MA6-02 — independent API and synchronization | Expected: OpenAPI lists the API operations, an independent HTTP write persists, and app refresh displays it. User reported live OpenAPI 3.1.0 and IDs API-01–API-16. I parsed the committed OpenAPI file: version 3.1.0, 16 distinct IDs, exactly API-01–API-16. `MA6-02-api-create.png` shows the PowerShell response for `ST-MA6-02` (id 6); `MA6-02-app-refresh.png` shows it in the desktop after refresh. Source inspection confirms the Desktop project references Client and no Infrastructure/EF/Npgsql project. |
| TC6-E08 — actual API restart | After restarting the API, GET returned student 5, equipment 8, and borrowing 5. Direct PostgreSQL readback returned `ST-500`, `EQ-008`, borrowing 5, status `Returned`, returned date `2026-12-04`, and equipment availability `true`. This was supervised manual restart plus SQL readback, in addition to the automated fresh-connection test. |

No credentials or connection strings are included in this record.
