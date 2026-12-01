# Lab 4 verification evidence

## Batch 1 - read-only checks (database: equipment_borrowing_evidence)
Baseline counts before: students 4, equipment 8, borrowings 5 (BASE-1-counts-before.png, 2026-11-30 21:59)

```text
### A01 - View Equipment Catalog (UC-01)   [criteria R1]
Date/time: 2026-11-30, 21:59-22:02; failed load 2026-12-01, approximately 16:20-16:29
Setup:      fresh database, sample data, "Show only available" unticked. Failed load: evidence
            database with PostgreSQL stopped.
Action:     opened Equipment tab; later opened it with the database stopped, then restarted
            PostgreSQL and pressed Refresh
Expected:   8 items EQ-001 to EQ-008; EQ-001..004 available, EQ-005..008 not; clear error on
            failed load and recovery afterward
Observed:   matched expected
            failed load: "Could not refresh the lists. Check that PostgreSQL is running, then
            press Refresh." After restart, Refresh cleared the error and loaded the list.
Empty state (database equipment_borrowing_clean): empty catalog: "No equipment has been registered yet."
DB readback: SELECT "Id","EquipmentNumber","Name","Description","IsAvailable" FROM "Equipment"
            ORDER BY "Id" -> 8 rows
Evidence:   A01-db.png, A01-app.png, A01-load-error.png, A01-empty.png
Result:     PASS for populated, empty and failed-load cases
```

```text
### A02 - Find Available Equipment (UC-02)   [criteria R1]
Date/time: 2026-11-30, 22:03-22:04; failed load 2026-12-01, approximately 16:20-16:29
Setup:      sample data, "Show only available" ticked. Failed load: PostgreSQL stopped.
Action:     ticked the filter; later ticked it with the database stopped
Expected:   only EQ-001, EQ-002, EQ-003, EQ-004; clear error on failed load
Observed:   matched expected
            failed load: "Could not load equipment. Check that PostgreSQL is running, then
            try again."
Empty state (database equipment_borrowing_clean): no available items: "No equipment is available right now."
DB readback: equipment query WHERE "IsAvailable" = true -> 4 rows
Evidence:   A02-app.png, A02-db.png, A02-load-error.png, A02-empty.png
Result:     PASS for populated, empty and failed-load cases
```

```text
### A04 - View Active Borrowings (UC-04)   [criteria R1]
Date/time: 2026-11-30, 22:32; failed load 2026-12-01, approximately 16:20-16:29
Setup:      sample data. Failed load: PostgreSQL stopped.
Action:     opened Active Borrowings tab; later reopened it with the database stopped
Expected:   4 rows: #1 Ana Reyes Laptop 02; #2 Camera, #3 Tripod, #4 Microphone (Ben Santos);
            all due 2026-10-08; #5 not listed; clear error on failed load
Observed:   matched expected
            failed load: "Could not load borrowings. Check that PostgreSQL is running, then
            try again."
Empty state (database equipment_borrowing_clean): empty list: "No active borrowings."
DB readback: Status = 'Active' join query -> 4 rows, same order
Evidence:   A04-app.png, A04-db.png, A04-load-error.png, A04-empty.png
Result:     PASS for populated, empty and failed-load cases
```

```text
### A07 - View Student Borrowing History (UC-07)   [criteria R6, R7]
Date/time: 2026-11-30, 22:36-22:44; failed load 2026-12-01, approximately 16:20-16:29
Setup:      sample data. Failed load: Ben Santos selected, PostgreSQL stopped.
Action:     loaded history for Ben Santos, Dodong, Carla Mendoza; later loaded Ben's history
            with the database stopped
Expected:   Ben: #2,#3,#4 Active, no "Returned" text. Dodong: #5 Speaker, Out 2026-09-20,
            Due 2026-09-27, Returned 2026-09-25. Carla: empty state. Clear error on failed load
Observed:   matched expected
            failed load: "Could not load history. Check the database connection and try again."
DB readback: per-student query -> 3 rows / 1 row / 0 rows
Async path: BorrowingsViewModel.LoadSelectedHistoryAsync -> BorrowingQueryService.GetHistoryAsync
            -> EfBorrowingRepository.GetHistoryAsync, awaited throughout (ToListAsync).
            IsLoading controls a progress bar.
Evidence:   A07-ben-app.png, A07-dodong-app.png, A07-carla-app.png, A07-ben-db.png,
            A07-dodong-db.png, A07-carla-db.png, A07-load-error.png
Result:     PASS for populated, empty and failed-load cases. Missing/stale selection pending;
            responsiveness not separately demonstrated
```

```text
### A08 - View Equipment Borrowing History (UC-08)   [criteria R6, R7]
Date/time: 2026-11-30, 22:51-22:56; failed load 2026-12-01, approximately 16:20-16:29
Setup:      sample data. Failed load: PostgreSQL stopped.
Action:     loaded history for EQ-004, EQ-006, EQ-001; later loaded EQ-004 with the database
            stopped
Expected:   EQ-004: #5 Dodong, Returned 2026-09-25. EQ-006: #2 Ben Santos, Active.
            EQ-001: empty state. Clear error on failed load
Observed:   matched expected
            failed load: "Could not load history. Check the database connection and try again."
DB readback: per-equipment query -> 1 row / 1 row / 0 rows
Async path: same as A07, filtered by equipment ID
Evidence:   A08-eq004-app.png, A08-eq006-app.png, A08-eq001-app.png, A08-eq006-db.png,
            A08-eq004-db.png, A08-eq001-db.png, A08-load-error.png
Result:     PASS for populated, empty and failed-load cases. Missing/stale selection pending;
            responsiveness not separately demonstrated
```

```text
### A09 - Search, Filter, and Sort Borrowings (UC-09)   [criteria R6, R7]
Date/time: 2026-11-30, 23:01-23:05; sorting and failed load 2026-12-01, approximately 16:14-16:29
Setup:      search/filter: sample data. Sorting: evidence database, 23 borrowings.
Action:     searched ben, 2023-0002, laptop, mic, %; status Active/Returned/All; ben+Returned;
            dodong+Returned; Clear; sorted by both date fields in both directions; searched
            with PostgreSQL stopped
Expected:   search/filter: #2-4 / #1 / #1 / #4 / no match / 4 rows / #5 / 5 rows / none / #5 /
            5 rows. Sorting matches database order with borrowing ID as tie-breaker. Clear error
            on failed load
Observed:   matched expected
            no match: "No borrowing records match this search."
            sorting checked in app: checkout asc first five 5,1,2,3,4; checkout desc first five
            25,24,23,22,21; due asc first ten 5,1,2,3,4,10,8,11,12,6; due desc first five
            25,24,23,22,21
            failed load: "Could not load borrowing records. Check the database connection and
            try again."
DB readback: search query per term; % literal check -> 0 and 0; status counts Active 4,
            Returned 1. Sorting (full database order):
            checkout asc:  5,1,2,3,4,6,7,8,9,10,11,12,13,14,15,16,19,20,21,22,23,24,25
            checkout desc: 25,24,23,22,21,20,19,16,15,14,13,12,11,10,9,8,7,6,4,3,2,1,5
            due asc:       5,1,2,3,4,10,8,11,12,6,7,9,13,14,15,16,19,20,21,22,23,24,25
            due desc:      25,24,23,22,21,20,19,16,15,14,13,9,7,6,12,11,8,10,4,3,2,1,5
Async path: BorrowingsViewModel.SearchAsync -> BorrowingQueryService.SearchAsync ->
            EfBorrowingRepository.SearchAsync, awaited throughout (ToListAsync).
            IsLoading controls a progress bar.
Evidence:   A09-ben-app.png, A09-2023-0002-app.png, A09-laptop-app.png, A09-no-match-app.png,
            A09-active-app.png, A09-returned-app.png, A09-dodong-returned-app.png,
            A09-clear-app.png, A09-sort-checkout-asc.png, A09-sort-db.png, A09-load-error.png.
            mic and ben+Returned recorded as text only
Result:     PASS for search, filters, combined criteria, reset, sorting, no match and connection
            error. Responsiveness not separately demonstrated
```

Baseline counts after: students 4, equipment 8, borrowings 5 (BASE-2-counts-after.png, 2026-11-30 23:12)

## Batch 2 - data-changing scenarios (database: equipment_borrowing_evidence)
Counts at start of batch 2: students 4, equipment 8, borrowings 5

```text
### A12 - Register Student (UC-12)   [criteria R4, R2]
Date/time: 2026-11-30 23:23 to 2026-12-01 10:43
Setup:      evidence database, 4 students (A12-before.png)
Action:     registered CMU-0099 / "Test Student One", contact blank; tried blank number, blank name,
            lowercase duplicate (cmu-0099), duplicate with surrounding spaces; then a direct INSERT
            of a duplicate normalized number
Expected:   one student persists after restart; each rejected request adds none; the database
            rejects duplicates
Observed:   valid:             "Student registered."
            blank number:      "Student number is required."
            blank name:        "Full name is required."
            duplicate (case):  "That student number is already registered."
            duplicate (space): "That student number is already registered."
DB readback: Students 5 rows; id 8, CMU-0099, IsAllowedToBorrow true; exactly one CMU-0099
            (A12-db.png). Name stored as "Test Student One," with a trailing comma; the earlier
            screenshots show it without the comma: [TO FILL: explain]
Restart readback: student still listed after restart (A12-restart-app.png)
Constraint test: direct INSERT of 'cmu-0099' with the existing normalized value ->
            ERROR duplicate key value violates unique constraint
            "IX_Students_StudentNumberNormalized", SQL state 23505 (A12-constraint.png). A first
            attempt that omitted the normalized column failed with 23502 and is not used.
Evidence:   A12-before.png, A12-valid-app.png, A12-blank-number-app.png, A12-blank-name-app.png,
            A12-dup-space-app.png (retake pending), A12-db.png, A12-restart-app.png,
            A12-dup-case-app.png, A12-constraint.png
Result:     PASS once the A12-dup-space-app.png retake is saved over the old file
```

```text
### A13 - Update Student Information (UC-13)   [criteria R4]
Date/time: 2026-12-01, 07:34-07:49
Setup:      student id 1 "Dodong" (2023-0001), contact null, 1 linked borrowing (#5 Returned)
            (A13-before-db.png, A13-before-borrowings.png)
Action:     selected a student (A13-select-app.png shows Ana Reyes loaded in the form); on
            student 1 changed the name to "Dodong Cruz" and added contact 0917-000-0001; then
            cleared the contact; tried blank number, blank name, duplicate 2023-0002, duplicate
            variant cmu-0099
Expected:   edits persist on the same id; borrowing links and history unchanged; rejected updates
            change nothing
Observed:   edit and clear contact: "Student information updated."
            blank number:      "Student number is required."
            blank name:        "Full name is required."
            duplicate number and variant: "That student number is already registered."
DB readback: id 1 = "Dodong Cruz", 2023-0001, contact null, IsAllowedToBorrow true; borrowing
            counts per student 1, 1, 3, 0, 0 as before; other students unchanged
            (A13-after-db.png). All 5 borrowings identical to the before state
            (A13-after-borrowings.png).
Restart readback: "Dodong Cruz" listed; history still shows #5 Speaker, Out 2026-09-20,
            Due 2026-09-27, Returned 2026-09-25
Evidence:   A13-before-db.png, A13-before-borrowings.png, A13-select-app.png, A13-edit-app.png,
            A13-clear-contact-app.png, A13-blank-number-app.png, A13-blank-name-app.png,
            A13-dup-app.png, A13-dup-variant-app.png, A13-after-db.png,
            A13-after-borrowings.png, A13-restart-app.png, A13-restart-history-app.png
Result:     PASS. The saved contact value was not read back before it was cleared
```

```text
### A14 - Change Student Borrowing Eligibility (UC-14)   [criteria R4]
Date/time: 2026-12-01, from 10:22
Setup:      Ben Santos (id 3) eligible with 3 active borrowings (#2, #3, #4); #5 Returned
Action:     restricted Ben; saved the same choice again; tried to issue EQ-001 (due 2026-12-04);
            returned #4 while restricted; permitted Ben; issued EQ-001
Expected:   restriction persists; repeat gives feedback and no change; new issue rejected; return
            allowed; after permit, a valid issue succeeds
Observed:   restrict: "Student is restricted from new borrowings"
            repeat:   "The student's eligibility is already set that way"
            issue while restricted: "This student is not eligible to borrow." (5 rows before and
            after)
            return #4: "Returned Microphone (borrowing #4)"; EQ-008 available; #2 and #3 still
            Active; Ben still restricted
            permit:   "Student may borrow equipment"
            issue:    "Successfully borrowed: HDMI Projector"
DB readback: Ben IsAllowedToBorrow false after restrict, true after permit. 6 borrowings:
            #6 Ben / EQ-001, 2026-12-01, due 2026-12-04, Active, item unavailable. #2 and #3
            Active, #4 and #5 Returned.
Restart readback: Ben still eligible in Student Management
Evidence:   A14-issue-rejected-app.png; readbacks recorded as text
Result:     PASS
```

```text
### A03 - Borrow Equipment (UC-03)   [criteria R1, R2]
Date/time: 2026-12-01, after A14
Setup:      after A14; Ben has 3 active (#2, #3, #6)
Action:     Dodong Cruz borrowed EQ-002 (due 2026-12-04) and EQ-003 (due 2026-12-03); then tried:
            Ben borrows EQ-004; Carla borrows EQ-004; Ana borrows EQ-002; Ana borrows EQ-003 due
            today (2026-12-01)
Expected:   valid borrows create one Active row each and make the item unavailable; each
            rejection adds no row
Observed:   success messages: not recorded (#7 and #8 created; see readback)
            Ben at limit:      "This student already has three active items" (wording not
                               confirmed)
            Carla ineligible:  "This student is not eligible to borrow." (wording not confirmed)
            Ana, unavailable:  "The equipment is not available" (wording not confirmed)
            Ana, due today:    "Expected return date must be after borrowing date" (wording not
                               confirmed)
DB readback: #7 Dodong / EQ-002 and #8 Dodong / EQ-003 Active, items unavailable; #1-#6
            unchanged. After the four rejections the table was unchanged (A03-after-db.png).
Restart readback: #7 and #8 listed under Active Borrowings
Evidence:   A03-after-db.png
Note:       Before A05, #1 and #8 were returned, and Dodong borrowed EQ-004 (#9, due 2026-12-06)
            and EQ-005 (#10, due 2026-12-02). State: 10 rows; Ana 0 active, Ben 3, Dodong 3;
            EQ-003 and EQ-008 available.
Result:     PASS for the cases run. Missing student/equipment case not recorded
```

```text
### A05 - Return Equipment (UC-05)   [criteria R1, R2]
Date/time: 2026-12-01, approximately 14:02 (screenshot time)
Setup:      10 borrowings; #2 (Ben, EQ-006) and #3 (Ben, EQ-007) Active. Two app windows.
Action:     window A returned #2. Both windows listed #3; window B returned it; window A, still
            showing #3, tried to return it
Expected:   record becomes Returned with today's date, item available, history kept; stale
            return rejected with no change
Observed:   return #2:        "Returned Camera (borrowing #2)"
            stale return #3:  "This borrowing was already returned."
DB readback: #2 Returned 2026-12-01, EQ-006 available, other rows unchanged
            (A05-return-db.png). #3 Returned once (window B), EQ-007 available; other rows
            identical to previous readback.
Restart readback: #2 and #3 not in Active Borrowings; History shows them Returned
Evidence:   A05-return-db.png
Result:     PASS for normal and stale/repeat return. Missing-selection case not run
```

```text
### A15 - Register Equipment (UC-15)   [criteria R5, R2]
Date/time: 2026-12-01, approximately 14:18 (screenshot time)
Setup:      8 equipment items
Action:     registered EQ-009 "Power Strip" and EQ-010 "Whiteboard"; tried a blank name and
            duplicate eq-001
Expected:   one new available item per registration with no active borrowing; rejected requests
            add none
Observed:   register EQ-010: "Equipment registered as available" (EQ-009 message not captured)
            blank name:      "Equipment name is required."
            duplicate:       "That equipment identifier is already registered. Choose New item
                             to get the next free ID."
DB readback: 10 rows; EQ-009 and EQ-010 available; rows 1-8 unchanged; no row from rejected
            requests. Description null because it was left blank.
Restart readback: form suggests EQ-011, showing EQ-010 persisted (A16-restart-app.png)
Evidence:   A15-registered.png
Type readback (2026-12-01, approximately 16:52): EQ-009 "Accessory", EQ-010 "Classroom"
Result:     PASS
```

```text
### A16 - Update Equipment Information (UC-16)   [criteria R5]
Date/time: 2026-12-01, approximately 14:27-14:32
Setup:      10 items; EQ-004 has #5 Returned and #9 Active, unavailable
Action:     renamed EQ-004 to "Speaker - edited" with description "Bluetooth speaker"; cleared
            the description; tried blank name and duplicate EQ-001
Expected:   edits persist on same item; availability and history unchanged; invalid edits
            rejected; availability not editable
Observed:   edit and clear description: "Equipment information updated."
            blank name:      "Equipment name is required."
            duplicate:       "That equipment identifier is already registered."
            form states: "Availability is managed by borrowing and return workflows; it cannot
            be changed here."
DB readback: 10 rows; EQ-004 "Speaker - edited", description null, unavailable; other rows
            unchanged (A16-after-db.png). #5 and #9 both show the new name (A16-history-db.png).
            Retest (approximately 16:52): saved "Bluetooth speaker" again; EQ-004
            "Speaker - edited", Description "Bluetooth speaker", unavailable
            (A16-after-edit-db.png). A16-after-db.png and the restart check are from before the
            retest, when the description was cleared.
Restart readback: EQ-004 listed as "Speaker - edited", Not Available
Evidence:   A16-edit-app.png, A16-clear-desc-app.png, A16-blank-name-app.png, A16-dup-app.png,
            A16-after-edit-db.png, A16-after-db.png, A16-history-db.png, A16-restart-app.png
Result:     PASS
```

## Batch 3 - multi-item checkout and recovery

```text
### A06 - Check Out Multiple Equipment Items (UC-06)   [criteria R3]
Date/time: 2026-12-01, approximately 15:23-16:07
Setup:      #11 and #12 (earlier Ben loans of EQ-006/EQ-007) were returned first, leaving Ben
            with 1 active loan (#6)
Action:     checked out EQ-006 + EQ-007 for Ben (exactly reaching the limit); tried over-limit,
            ineligible, one-item and today's-date requests; forced a database failure during a
            checkout; restarted; tried a stale checkout with two windows
Expected:   success creates two Active loans; rejected or failed requests save no loans or
            availability changes; results persist after restart
Observed:   success:        "Checked out 2 items together."
            over limit:     "This checkout would exceed the limit of three active items."
            Carla:          "This student is not eligible to borrow."
            Ana, one item:  "Tick at least two available items for a multi-item checkout."
            Ana, due today (rerun): "Expected return date must be after today."
            forced failure: "The checkout was not confirmed. Check the database connection,
                            refresh, and try again."
            stale checkout: window B issued EQ-008 + EQ-009 to Ana; window A, not refreshed,
                            tried them for Test Student One:
                            "Equipment [TO FILL: 8 or 9] is not available."
DB readback: success: #13 and #14, Ben, due 2026-12-15, Active, items unavailable.
            After over-limit rejection: 14 rows, unchanged.
            Additional valid checkout #15/#16 (Ana, EQ-003/EQ-008), later returned; not
            rejection evidence.
            Stale test was tried more than once. Final readback: 22 rows. #19-#22 are returned
            attempts; #23/#24 Active for Ana. No loan for Test Student One.
Failure point: temporary AFTER INSERT trigger on Borrowings raising an exception for
            EquipmentId 10 (EQ-010). Checkout of EQ-003 + EQ-010 for Test Student One.
            Before: last_id 16, total_rows 16, both items available.
            After:  last_id 18, total_rows 16, both items available.
            IDs advanced and the trigger raises only after the EQ-010 row is inserted, so a
            write was attempted. Nothing partial remained. Trigger removed.
Restart readback: 16 rows; #13 and #14 Active and listed in the app; no loan for Test Student One
Source:     duplicate selections rejected in BorrowEquipmentService.BorrowMultipleAsync
            (Application/Services/BorrowingService.cs); transaction and rollback in
            EfBorrowingRepository.CheckoutAtomicallyAsync. UI is coded to disable unavailable
            items.
Evidence:   A06-success-app.png, A06-reject-limit-app.png, A06-forced-failure-app.png,
            A06-failure-after-db.png, A06-stale-app.png; query results below
Result:     PASS for the cases run. Unavailable item covered by the stale checkout.
            Missing-reference case not run; duplicate rejection checked in source only
```

A06 saved results (Id, Name, EquipmentNumber, ExpectedReturnOn, Status, IsAvailable). IsAvailable is the item's current state at query time.

```text
After successful checkout (14 rows; selected rows):
11  Ben Santos   EQ-006  2026-12-03  Returned  false
12  Ben Santos   EQ-007  2026-12-03  Returned  false
13  Ben Santos   EQ-006  2026-12-15  Active    false
14  Ben Santos   EQ-007  2026-12-15  Active    false

After stale checkout tests (22 rows):
1   Ana Reyes    EQ-005  2026-10-08  Returned  false
2   Ben Santos   EQ-006  2026-10-08  Returned  false
3   Ben Santos   EQ-007  2026-10-08  Returned  false
4   Ben Santos   EQ-008  2026-10-08  Returned  false
5   Dodong Cruz  EQ-004  2026-09-27  Returned  false
6   Ben Santos   EQ-001  2026-12-04  Active    false
7   Dodong Cruz  EQ-002  2026-12-04  Active    false
8   Dodong Cruz  EQ-003  2026-12-03  Returned  true
9   Dodong Cruz  EQ-004  2026-12-06  Active    false
10  Dodong Cruz  EQ-005  2026-12-02  Active    false
11  Ben Santos   EQ-006  2026-12-03  Returned  false
12  Ben Santos   EQ-007  2026-12-03  Returned  false
13  Ben Santos   EQ-006  2026-12-15  Active    false
14  Ben Santos   EQ-007  2026-12-15  Active    false
15  Ana Reyes    EQ-003  2026-12-15  Returned  true
16  Ana Reyes    EQ-008  2026-12-15  Returned  false
19  Ana Reyes    EQ-008  2026-12-15  Returned  false
20  Ana Reyes    EQ-009  2026-12-15  Returned  false
21  Ana Reyes    EQ-008  2026-12-15  Returned  false
22  Ana Reyes    EQ-009  2026-12-15  Returned  false
23  Ana Reyes    EQ-008  2026-12-15  Active    false
24  Ana Reyes    EQ-009  2026-12-15  Active    false
```

```text
### A17 - Migrations and Database Constraints (Cross-cutting)   [criteria R2]
Date/time: 2026-12-01, approximately 16:55-17:11
Setup:      constraint tests: evidence database. Migration: new empty database
            equipment_borrowing_clean.
Action:     ran four invalid INSERTs; applied migrations with dotnet ef database update;
            inspected migration history and schema
Expected:   all invalid writes rejected; migration builds the schema on a clean database
Observed:   missing student: foreign key violation FK_Borrowings_Students_StudentId (23503)
            duplicate student number: IX_Students_StudentNumberNormalized (23505)
            duplicate equipment ID: IX_Equipment_EquipmentNumberNormalized (23505)
            second active loan for EQ-005: UX_Borrowings_Equipment_Active (23505)
            migration: "Applying migration '20261119125001_InitialPostgresCreate'." then "Done."
            (the initial failed history query is expected before that table exists)
DB readback: after the rejected writes: 5 students, 10 equipment, 23 borrowings (unchanged).
            History: 20261119125001_InitialPostgresCreate. Schema shows primary keys, both
            foreign keys, both check constraints, unique normalized-number indexes and the
            filtered one-active-loan index.
Evidence:   A17-migration.png, A17-history.png, A17-schema.png; errors and counts as text
Result:     PASS
```

```text
### A18 - Failure, Recovery and Architecture (Cross-cutting)   [criteria R3, R7, R8]
Date/time: 2026-12-01, approximately 16:07-16:14
Setup:      22 borrowings, EQ-003 available; Ana Reyes, EQ-003, due 2026-12-15 selected
Action:     stopped PostgreSQL and tried to borrow; restarted it, checked the database, then
            retried in the same app window
Expected:   clear failure, no false success or partial change; borrowing works after recovery
Observed:   database stopped: "The borrowing was not confirmed. Check the database connection,
                              refresh, and try again."
            retry:            "Successfully borrowed: Extension Cord"
DB readback: before (final A06 readback): 22 rows, EQ-003 available.
            After restart, before retry: total_rows 22, eq003_available true.
            After retry: total_rows 23, eq003_available false.
Architecture (from source):
            View -> ViewModel -> Application service -> repository interface -> EF Core
            repository -> PostgreSQL.
            IDbContextFactory: each repository operation creates and disposes its own
            short-lived DbContext. Repositories are singletons because they only hold the
            factory. Services and ViewModels are registered as transient.
            Checkout and return each use one transaction. Checkout locks the student and
            equipment rows, rechecks eligibility, limit and availability, then saves loans and
            availability together. Return updates loan and equipment together. An unknown
            commit result is reported without automatic retry.
Source:     App.axaml.cs; PersistenceServiceCollectionExtensions.cs; EfBorrowingRepository.cs
Evidence:   A18-borrow-failure.png, A18-recovery-success.png
Result:     PASS for disconnect-before-operation and recovery. Unknown commit outcome not
            simulated
```

## Missing-record tests (database: equipment_borrowing_clean)
Run on 2026-12-01 by deleting each record after the app had loaded it. Final counts: 0 equipment,
0 borrowings. The app messages are NOT YET CONFIRMED. Keep each line only after checking it,
then add it to that case's record and update its Result line.

| Case | Expected message | Observed | Screenshot |
|---|---|---|---|
| A05 missing loan | Borrowing [number] does not exist. | [TO FILL] | A05-missing.png |
| A08 missing equipment | The selected equipment no longer exists. Choose another item. | [TO FILL] | A08-missing.png |
| A07 missing student | The selected student no longer exists. Choose another one. | [TO FILL] | A07-missing.png |
| A06 missing item | Equipment [number] does not exist. | [TO FILL] | A06-missing.png |
| A03 missing item | Equipment [number] does not exist. | [TO FILL] | A03-missing.png |

```text
### A19 - Documentation Review (Cross-cutting)   [criteria R8]
Result:     PENDING - follow the README from a fresh clone and check that the documents,
            screenshots and application agree
```
