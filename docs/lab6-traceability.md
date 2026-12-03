# Laboratory Activity 6 Traceability

## Baseline and architecture

Baseline: the existing `lab5-submitted` tag, resolving to `a247df4` (`docs: put Lab 5 overview before Lab 4`). This was verified in the repository. The final Lab 6 revision is identified by the annotated `lab6-submitted` tag, which points to the commit containing this completed traceability record and the passing fixed-date test run.

The desktop project references Domain, Application, Contracts, and Client. It does not reference Infrastructure, EF Core, Npgsql, or a DbContext. The API composes the application and PostgreSQL persistence. `EquipmentBorrowingApiClient` performs the desktop HTTP calls. Source evidence: `src/EquipmentBorrowing.Desktop/EquipmentBorrowing.Desktop.csproj`, `src/EquipmentBorrowing.Client/EquipmentBorrowingApiClient.cs`, and `src/EquipmentBorrowing.Api/Program.cs`. MA6-02 screenshots show the independent API-created student and its appearance in the desktop after refresh.

## Use-case traceability

The test IDs below resolve one-to-one to the exact method names listed in [the test execution record](lab6-test-record.md#automated-objectives). The fixed-date current revision has now passed all 22 objectives; see [`lab6-fixed-date-test-run.txt`](lab6-evidence/lab6-fixed-date-test-run.txt). The cells retain the earlier checkpoint's run status for history; any “rerun pending” wording refers to the period before the fixed-date full run and is now superseded. Evidence for each automated row is the named actual test method in `CatalogTests.cs` plus the recorded execution results.

| UC | Business rules | API | TC6 objective(s) | Actual test method(s) | Previous checkpoint status | Evidence |
|---|---|---|---|---|---|---|
| UC-01 | BR-05–07, 10, 19 | API-01 | U01, E07 | `TC6_U01_Catalog_returns_seeded_equipment_and_empty_catalog_without_writes`; `TC6_E07_Transport_server_error_and_lost_acknowledgement_are_distinct_and_not_retried` | Prior checkpoint 22/22; rerun pending | Test record; API/client source |
| UC-02 | BR-10, 19 | API-01 | U02 | `TC6_U02_Available_filter_includes_only_available_items_and_handles_none_available` | Prior checkpoint 22/22; rerun pending | Test record |
| UC-03 | BR-08–11, 14–16, 19 | API-10, 13 | U03, E02, E03, E05, E07, E08 | `TC6_U03_Single_borrowing_returns_location_and_persists_active_record`; E02, E03, E05, E07, E08 methods | Prior checkpoint 22/22; rerun pending | Test record; MA6-02 API/app images; E08 restart/readback record |
| UC-04 | BR-14, 19 | API-14 | U04, U09 | `TC6_U04_Active_borrowings_return_exact_active_records_and_related_names`; `TC6_U09_Search_filters_sorting_combination_reset_and_ties_are_deterministic` | Prior checkpoint 22/22; rerun pending | Test record |
| UC-05 | BR-10, 13–14, 19 | API-12, 13 | U05, U14, E08 | `TC6_U05_Return_preserves_history_and_rejects_repeat_without_changes`; U14 and E08 methods | Prior checkpoint 22/22; rerun pending | Test record; E08 restart/readback record |
| UC-06 | BR-08–12, 14–16, 19 | API-11 | U06, E02–E05, E07 | `TC6_U06_Multi_item_checkout_creates_both_records_and_updates_both_items`; E02–E05 and E07 methods | Prior checkpoint 22/22; rerun pending | Test record |
| UC-07 | BR-14, 19 | API-03, 15 | U07 | `TC6_U07_Student_history_returns_active_returned_empty_and_missing_results` | Prior checkpoint 22/22; rerun pending | Test record |
| UC-08 | BR-14, 19 | API-07, 16 | U08, U16 | `TC6_U08_Equipment_history_returns_related_active_returned_empty_and_missing_results`; `TC6_U16_Update_equipment_preserves_availability_and_borrowing_history` | Prior checkpoint 22/22; rerun pending | Test record |
| UC-09 | BR-17, 19 | API-14 | U09, E03 | `TC6_U09_Search_filters_sorting_combination_reset_and_ties_are_deterministic`; `TC6_E03_Protocol_and_business_errors_have_safe_responses_and_no_database_writes` | Prior checkpoint 22/22; rerun pending | Test record |
| UC-12 | BR-01–02, 16, 19 | API-03, 04 | U12, E01, E08 | `TC6_U12_Register_student_returns_location_defaults_and_durable_row`; E01 and E08 methods | Prior checkpoint 22/22; rerun pending | Test record; MA6-02 images |
| UC-13 | BR-01–03, 14, 16, 19 | API-02, 03, 05, 15 | U13, E01, E06 | `TC6_U13_Update_student_keeps_identity_and_borrowing_relationships`; E01 and E06 methods | Prior checkpoint 22/22; rerun pending | Test record |
| UC-14 | BR-04, 08, 13–14, 19 | API-06, 10, 12 | U14 | `TC6_U14_Eligibility_restriction_return_reenable_and_issue_follow_rules` | Prior checkpoint 22/22; rerun pending | Test record |
| UC-15 | BR-05–06, 10, 16, 19 | API-07, 08 | U15, E01, E08 | `TC6_U15_Register_equipment_returns_location_available_default_and_rejects_duplicate`; E01 and E08 methods | Prior checkpoint 22/22; rerun pending | Test record; E08 restart/readback record |
| UC-16 | BR-05–07, 10, 14, 16, 19 | API-07, 09, 16 | U16, E01, E06 | `TC6_U16_Update_equipment_preserves_availability_and_borrowing_history`; E01 and E06 methods | Prior checkpoint 22/22; rerun pending | Test record |

## API operation coverage

The fixed-date current revision passed all 22 objectives, including these API tests, as recorded in the test execution record. Each API operation below is exercised by an identified test method through the real HTTP pipeline. The listed outcomes are checkpoint results; evidence locations point to the test source/record, with manual API/UI evidence identified where applicable.

| API | Contract | Automated test method(s) | Prior result | Evidence |
|---|---|---|---|---|
| API-01 | GET equipment/list filter | `TC6_U01_Catalog_returns_seeded_equipment_and_empty_catalog_without_writes`; `TC6_U02_Available_filter_includes_only_available_items_and_handles_none_available` | Passed on `cf35876`; rerun pending | `CatalogTests.cs`; execution record |
| API-02 | GET students/search | `TC6_U13_Update_student_keeps_identity_and_borrowing_relationships` | Passed on `cf35876`; rerun pending | `CatalogTests.cs`; execution record |
| API-03 | GET student detail | `TC6_U07_Student_history_returns_active_returned_empty_and_missing_results`; `TC6_U12_Register_student_returns_location_defaults_and_durable_row`; `TC6_U13_Update_student_keeps_identity_and_borrowing_relationships` | Passed on `cf35876`; rerun pending | `CatalogTests.cs`; execution record |
| API-04 | POST student | `TC6_U12_Register_student_returns_location_defaults_and_durable_row`; `TC6_E01_Normalized_identifiers_reject_api_and_direct_database_duplicates` | Passed on `cf35876`; rerun pending | `CatalogTests.cs`; MA6-02 independent-create screenshots |
| API-05 | PUT student | `TC6_U13_Update_student_keeps_identity_and_borrowing_relationships`; `TC6_E01_Normalized_identifiers_reject_api_and_direct_database_duplicates`; `TC6_E06_Optional_fields_clear_and_invalid_protected_edits_leave_rows_unchanged` | Passed on `cf35876`; rerun pending | `CatalogTests.cs`; execution record |
| API-06 | PATCH eligibility | `TC6_U14_Eligibility_restriction_return_reenable_and_issue_follow_rules` | Passed on `cf35876`; rerun pending | `CatalogTests.cs`; execution record |
| API-07 | GET equipment detail | `TC6_U08_Equipment_history_returns_related_active_returned_empty_and_missing_results`; `TC6_U15_Register_equipment_returns_location_available_default_and_rejects_duplicate`; `TC6_U16_Update_equipment_preserves_availability_and_borrowing_history` | Passed on `cf35876`; rerun pending | `CatalogTests.cs`; execution record |
| API-08 | POST equipment | `TC6_U15_Register_equipment_returns_location_available_default_and_rejects_duplicate`; `TC6_E01_Normalized_identifiers_reject_api_and_direct_database_duplicates` | Passed on `cf35876`; rerun pending | `CatalogTests.cs`; execution record |
| API-09 | PUT equipment | `TC6_U16_Update_equipment_preserves_availability_and_borrowing_history`; `TC6_E01_Normalized_identifiers_reject_api_and_direct_database_duplicates`; `TC6_E06_Optional_fields_clear_and_invalid_protected_edits_leave_rows_unchanged` | Passed on `cf35876`; rerun pending | `CatalogTests.cs`; execution record |
| API-10 | POST single borrowing | `TC6_U03_Single_borrowing_returns_location_and_persists_active_record`; `TC6_U14_Eligibility_restriction_return_reenable_and_issue_follow_rules`; `TC6_E02_Borrowing_limits_allow_exact_boundary_and_reject_over_limit_atomically`; `TC6_E03_Protocol_and_business_errors_have_safe_responses_and_no_database_writes`; `TC6_E05_Stale_checkout_conflicts_and_database_blocks_second_active_equipment_row`; `TC6_E07_Transport_server_error_and_lost_acknowledgement_are_distinct_and_not_retried`; `TC6_E08_Creates_borrowing_and_return_persist_across_fresh_connections` | Passed on `cf35876`; rerun pending | `CatalogTests.cs`; execution record; E08 readback |
| API-11 | POST multi-item checkout | `TC6_U06_Multi_item_checkout_creates_both_records_and_updates_both_items`; TC6-E02–E05; `TC6_E07_Transport_server_error_and_lost_acknowledgement_are_distinct_and_not_retried` | Passed on `cf35876`; rerun pending | `CatalogTests.cs`; execution record |
| API-12 | POST return | `TC6_U05_Return_preserves_history_and_rejects_repeat_without_changes`; `TC6_U14_Eligibility_restriction_return_reenable_and_issue_follow_rules`; `TC6_E08_Creates_borrowing_and_return_persist_across_fresh_connections` | Passed on `cf35876`; rerun pending | `CatalogTests.cs`; execution record; E08 readback |
| API-13 | GET borrowing detail | `TC6_U03_Single_borrowing_returns_location_and_persists_active_record`; `TC6_U05_Return_preserves_history_and_rejects_repeat_without_changes`; `TC6_E08_Creates_borrowing_and_return_persist_across_fresh_connections` | Passed on `cf35876`; rerun pending | `CatalogTests.cs`; execution record |
| API-14 | GET borrowing search/filter/sort | `TC6_U04_Active_borrowings_return_exact_active_records_and_related_names`; `TC6_U09_Search_filters_sorting_combination_reset_and_ties_are_deterministic`; `TC6_E03_Protocol_and_business_errors_have_safe_responses_and_no_database_writes` | Passed on `cf35876`; rerun pending | `CatalogTests.cs`; execution record |
| API-15 | GET student history | `TC6_U07_Student_history_returns_active_returned_empty_and_missing_results`; `TC6_U13_Update_student_keeps_identity_and_borrowing_relationships` | Passed on `cf35876`; rerun pending | `CatalogTests.cs`; execution record |
| API-16 | GET equipment history | `TC6_U08_Equipment_history_returns_related_active_returned_empty_and_missing_results`; `TC6_U16_Update_equipment_preserves_availability_and_borrowing_history` | Passed on `cf35876`; rerun pending | `CatalogTests.cs`; execution record |

## Edge cases and persistence

TC6-E01–E08 each have an enabled `[Fact]` and meaningful assertions in `tests/EquipmentBorrowing.ApiTests/CatalogTests.cs`. The test record lists the exact method, outcome, and corrections/retests. E01 and E04/E05 include direct PostgreSQL constraint/transaction checks; E08 performs fresh-connection checks. A user-supervised API restart was also verified by GET requests and a PostgreSQL readback, recorded in the test record.

## Manual acceptance status

| Check | Actual method/observation | Execution result | Evidence |
|---|---|---|---|
| MA6-01 responsiveness, API error, and recovery | Supervised desktop walkthrough; user reports interacting with the app during the delay and confirms it stayed responsive | Completed per user observation | `MA6-01-delayed.png`, `MA6-01-api-offline.png`, `MA6-01-recovered.png`; observation recorded in test record |
| MA6-02 API boundary and synchronization | Independent PowerShell HTTP create, UI refresh, OpenAPI listing, and source dependency inspection | Completed; user-reported live OpenAPI IDs API-01–16 match the 16 distinct IDs parsed from the committed 3.1.0 document | `MA6-02-api-create.png`, `MA6-02-app-refresh.png`; source paths above |

## Manual evidence index

| File | Evidence |
|---|---|
| `lab6-evidence/MA6-01-delayed.png` | Desktop loading state during delayed API response |
| `lab6-evidence/MA6-01-api-offline.png` | API unavailable message |
| `lab6-evidence/MA6-01-recovered.png` | Successful list refresh after recovery |
| `lab6-evidence/MA6-02-api-create.png` | OpenAPI operation IDs and independent API-created student |
| `lab6-evidence/MA6-02-app-refresh.png` | API-created student visible in desktop app after refresh |
