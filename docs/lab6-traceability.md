# Laboratory Activity 6 Traceability

## Baseline and architecture

The baseline is the committed Lab 5 submission tag `lab5-submitted` at `a247df4`. Activity 6 adds the test project and evidence without changing the Lab 5 baseline. The desktop calls the API through `EquipmentBorrowing.Client`; the API composes application and PostgreSQL persistence. The integration suite targets the API over HTTP and checks PostgreSQL state independently. See `tests/EquipmentBorrowing.ApiTests/EquipmentBorrowing.ApiTests.csproj` and `CatalogTests.cs`.

## Use-case coverage

| Requirement | API operation(s) | Automated test | Evidence/result |
|---|---|---|---|
| UC-01 equipment catalog | API-01 | TC6_U01 | 22/22 full run |
| UC-02 availability filter | API-01 | TC6_U02 | 22/22 full run |
| UC-03 single borrow | API-10, API-13 | TC6_U03 | 22/22 full run; MA6-02 app evidence |
| UC-04 active borrowings | API-14 | TC6_U04 | 22/22 full run |
| UC-05 return | API-12, API-13 | TC6_U05 | 22/22 full run |
| UC-06 multi-item checkout | API-11 | TC6_U06 | 22/22 full run |
| UC-07 student history | API-02, API-03, API-15 | TC6_U07 | 22/22 full run |
| UC-08 equipment history | API-01, API-07, API-16 | TC6_U08 | 22/22 full run |
| UC-09 search, filter, sort | API-14 | TC6_U09 | 22/22 full run |
| UC-12 register student | API-04 | TC6_U12 | 22/22 full run; MA6-02 independent create and app refresh |
| UC-13 edit student | API-02, API-03, API-05 | TC6_U13 | 22/22 full run |
| UC-14 eligibility | API-02, API-03, API-06 | TC6_U14 | 22/22 full run |
| UC-15 register equipment | API-08 | TC6_U15 | 22/22 full run |
| UC-16 edit equipment | API-01, API-07, API-09 | TC6_U16 | 22/22 full run |

## Error and persistence coverage

| Case | Test | Verification |
|---|---|---|
| E01 duplicate identifiers | TC6_E01 | Normalized duplicate rejection through API and direct database constraint |
| E02 borrowing limit | TC6_E02 | Boundary allowed; over-limit request rejected atomically |
| E03 invalid protocol/business requests | TC6_E03 | Safe error responses and unchanged database state |
| E04 database failure | TC6_E04 | Safe server response and transaction rollback |
| E05 stale/concurrent checkout | TC6_E05 | Conflict handling and database uniqueness protection |
| E06 optional and protected edits | TC6_E06 | Optional fields clear; invalid protected edits preserve rows |
| E07 client/API outcome handling | TC6_E07 | Transport, server, and lost acknowledgement are distinct; no automatic retry |
| E08 restart persistence | TC6_E08 | Fresh-connection persistence automated; manual API restart and PostgreSQL readback also recorded in test record |

## API operation inventory

The MA6-02 OpenAPI check reported OpenAPI 3.1.0 and all 16 operation IDs. The operation-to-route mapping is documented in [`lab5-api-contract.md`](lab5-api-contract.md): API-01–09 cover equipment and student catalog/management; API-10–13 cover borrowing, checkout, return, and borrowing detail; API-14 covers borrowing search; API-15 and API-16 expose student and equipment histories. Together the UC and E-case tests exercise those operations, with MA6-02 recording the live OpenAPI inventory.

## Manual evidence index

| File | Evidence |
|---|---|
| `lab6-evidence/MA6-01-delayed.png` | Desktop loading state during delayed API response |
| `lab6-evidence/MA6-01-api-offline.png` | API unavailable message |
| `lab6-evidence/MA6-01-recovered.png` | Successful list refresh after recovery |
| `lab6-evidence/MA6-02-api-create.png` | OpenAPI operation IDs and independent API-created student |
| `lab6-evidence/MA6-02-app-refresh.png` | API-created student visible in desktop app after refresh |
