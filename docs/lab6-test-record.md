# Laboratory Activity 6 Test Execution Record

Date of final user-reported automated run: 2026-12-04 (Asia/Manila). Baseline: `lab5-submitted` at `a247df4`. Test project: `tests/EquipmentBorrowing.ApiTests/EquipmentBorrowing.ApiTests.csproj`.

## Environment and execution

The suite is an xUnit integration suite. It sends HTTP requests to the running ASP.NET Core API and verifies database state through Npgsql. The API and tests must use the same dedicated PostgreSQL database, `equipment_borrowing_lab6_test`. Each test resets its fixture; the test code checks the current database name before modifying data. Database snapshots use fresh connections. No production or Lab 5 database is required.

The user applied the EF migration to the dedicated Lab 6 database, configured `LAB6_API_BASE_URL` and `LAB6_TEST_CONNECTION_STRING`, and ran:

```powershell
dotnet test tests/EquipmentBorrowing.ApiTests/EquipmentBorrowing.ApiTests.csproj
```

Final reported result: **22 total, 22 passed, 0 failed, 0 skipped**. The focused `TC6_E08` rerun also passed, 1/1. An earlier run had 19 passing tests and one failed assertion in E06; the assertion expected `conflict`, while the API returned its stable `duplicate_identifier` code. E06 was corrected and passed in the subsequent full run. E07's expected message was also aligned with the actual `outcome_unknown` response; the subsequent full run passed 21/21, and the final full run passed 22/22. These were test expectation corrections; no application defect was identified by those failures.

## Automated test results

| Objective | Test method | Result |
|---|---|---|
| UC-01 | `TC6_U01_Catalog_returns_seeded_equipment_and_empty_catalog_without_writes` | Passed |
| UC-02 | `TC6_U02_Available_filter_includes_only_available_items_and_handles_none_available` | Passed |
| UC-03 | `TC6_U03_Single_borrowing_returns_location_and_persists_active_record` | Passed |
| UC-04 | `TC6_U04_Active_borrowings_return_exact_active_records_and_related_names` | Passed |
| UC-05 | `TC6_U05_Return_preserves_history_and_rejects_repeat_without_changes` | Passed |
| UC-06 | `TC6_U06_Multi_item_checkout_creates_both_records_and_updates_both_items` | Passed |
| UC-07 | `TC6_U07_Student_history_returns_active_returned_empty_and_missing_results` | Passed |
| UC-08 | `TC6_U08_Equipment_history_returns_related_active_returned_empty_and_missing_results` | Passed |
| UC-09 | `TC6_U09_Search_filters_sorting_combination_reset_and_ties_are_deterministic` | Passed |
| UC-12 | `TC6_U12_Register_student_returns_location_defaults_and_durable_row` | Passed |
| UC-13 | `TC6_U13_Update_student_keeps_identity_and_borrowing_relationships` | Passed |
| UC-14 | `TC6_U14_Eligibility_restriction_return_reenable_and_issue_follow_rules` | Passed |
| UC-15 | `TC6_U15_Register_equipment_returns_location_available_default_and_rejects_duplicate` | Passed |
| UC-16 | `TC6_U16_Update_equipment_preserves_availability_and_borrowing_history` | Passed |
| Error E01 | `TC6_E01_Normalized_identifiers_reject_api_and_direct_database_duplicates` | Passed |
| Error E02 | `TC6_E02_Borrowing_limits_allow_exact_boundary_and_reject_over_limit_atomically` | Passed |
| Error E03 | `TC6_E03_Protocol_and_business_errors_have_safe_responses_and_no_database_writes` | Passed |
| Error E04 | `TC6_E04_Postgres_failure_after_insert_returns_safe_500_and_rolls_back_checkout` | Passed |
| Error E05 | `TC6_E05_Stale_checkout_conflicts_and_database_blocks_second_active_equipment_row` | Passed |
| Error E06 | `TC6_E06_Optional_fields_clear_and_invalid_protected_edits_leave_rows_unchanged` | Passed |
| Error E07 | `TC6_E07_Transport_server_error_and_lost_acknowledgement_are_distinct_and_not_retried` | Passed |
| Error E08 | `TC6_E08_Creates_borrowing_and_return_persist_across_fresh_connections` | Passed |

## Manual checks and evidence

| Check | Evidence and observed result |
|---|---|
| MA6-01 — API delay, failure, and recovery | `lab6-evidence/MA6-01-delayed.png` shows the loading indicator while the Equipment page is waiting. `MA6-01-api-offline.png` shows the API-unavailable message; `MA6-01-recovered.png` shows the list refresh success after recovery. The supplied evidence establishes these UI states. Whether navigation or other interaction stayed responsive during the delay was not confirmed. |
| MA6-02 — OpenAPI and independent API write | User reported OpenAPI 3.1.0 with 16 operation IDs. `MA6-02-api-create.png` shows the separate PowerShell API create and response for student `ST-MA6-02` (id 6); `MA6-02-app-refresh.png` shows the student in the desktop app after refresh. |
| E08 — persistence across API restart | After restarting the API, GET requests returned student 5, equipment 8, and borrowing 5. A direct PostgreSQL query then returned `ST-500`, `EQ-008`, borrowing 5, status `Returned`, returned date `2026-12-04`, and equipment available `true`. |

Evidence files are stored in [`lab6-evidence/`](lab6-evidence/). No passwords or connection strings are recorded here.
