# Lab 5 acceptance runner: T01-T06 and the scripted parts of T08.
# Run from the repository root with the API already running (see README).
# Needs: psql on PATH, $env:PGPASSWORD set to your LOCAL postgres password (never commit it),
#        and a disposable database named equipment_borrowing_lab5_test (the reset SQL refuses any other).
# Output: docs/lab5-evidence/transcript-<time>.md  (requests, status codes, fresh-connection DB state)

param(
  [string]$Api    = "http://localhost:5080",
  [string]$Db     = "equipment_borrowing_lab5_test",
  [string]$DbHost = "localhost",
  [string]$DbUser = "postgres",
  [string[]]$Tests = @("T01","T02","T03","T04","T05","T06","T08")
)
$ErrorActionPreference = "Stop"
if (-not (Get-Command psql -ErrorAction SilentlyContinue)) { throw "psql not found on PATH (add C:\Program Files\PostgreSQL\<version>\bin)." }
if (-not $env:PGPASSWORD) { throw "Set `$env:PGPASSWORD to your local PostgreSQL password first." }
Add-Type -AssemblyName System.Net.Http
$http = New-Object System.Net.Http.HttpClient
$http.Timeout = [TimeSpan]::FromSeconds(30)
$outDir = "docs/lab5-evidence"
New-Item -ItemType Directory -Force $outDir | Out-Null
$log = Join-Path $outDir ("transcript-" + (Get-Date -Format "yyyyMMdd-HHmm") + ".md")
$today = Get-Date -Format "yyyy-MM-dd"
$due   = (Get-Date).AddDays(2).ToString("yyyy-MM-dd")
$script:fail = 0
$stateFile = Join-Path $env:TEMP "lab5-state.sql"
Set-Content -Path $stateFile -Encoding UTF8 -Value @'
SELECT b."Id" AS borrowing, s."StudentNumber" AS student, e."EquipmentNumber" AS item, b."Status", b."ExpectedReturnOn" AS due, b."ReturnedOn" AS returned
FROM "Borrowings" b JOIN "Students" s ON s."Id"=b."StudentId" JOIN "Equipment" e ON e."Id"=b."EquipmentId" ORDER BY b."Id";
SELECT "Id", "EquipmentNumber" AS item, "Name", "IsAvailable" FROM "Equipment" ORDER BY "Id";
SELECT "Id", "StudentNumber", "Name", "Contact", "IsAllowedToBorrow" FROM "Students" ORDER BY "Id";
'@

function Log([string]$t) { Add-Content -Path $log -Value $t -Encoding UTF8; Write-Host $t }
function Invoke-Sql([string[]]$a) {
  # Windows PowerShell 5.1 treats any stderr text from a native program as a terminating error when
  # $ErrorActionPreference is Stop, so relax it for the call and check the exit code instead.
  $old = $ErrorActionPreference; $ErrorActionPreference = "Continue"
  try { $out = (& psql.exe -h $DbHost -U $DbUser -d $Db -X -q -v ON_ERROR_STOP=1 @a 2>&1 | ForEach-Object { "$_" } | Out-String) }
  finally { $ErrorActionPreference = $old }
  if ($LASTEXITCODE -ne 0) { throw ("psql failed (exit " + $LASTEXITCODE + "): " + $out) }
  return $out
}
function Cnt($j) { if ($null -eq $j) { 0 } else { @($j).Count } }
function Check([string]$what, [bool]$ok) { if ($ok) { Log "- $what : PASS" } else { $script:fail++; Log "- $what : FAIL" } }
function Same([string]$a, [string]$b, [string]$what) { Check $what ($a -eq $b) }
function Pause([string]$msg) { Log "> MANUAL STEP: $msg"; Read-Host "Do it, then press Enter" | Out-Null }
function Snap([string]$label) {
  $t = Invoke-Sql @("-f", $stateFile)
  Log ("DB state - " + $label + " (fresh psql connection):")
  Log ('    ' + ($t.TrimEnd() -replace "`r?`n", "`n    "))
  return $t
}
function Call([string]$m, [string]$p, $body = $null, [int]$expect = 200, [switch]$Quiet) {
  $req = [System.Net.Http.HttpRequestMessage]::new([System.Net.Http.HttpMethod]::new($m), ($Api + $p))
  $bodyText = ""
  if ($null -ne $body) {
    $bodyText = ($body | ConvertTo-Json -Depth 6 -Compress)
    $req.Content = [System.Net.Http.StringContent]::new($bodyText, [Text.Encoding]::UTF8, "application/json")
  }
  try { $resp = $http.SendAsync($req).GetAwaiter().GetResult() }
  catch {
    if (-not $Quiet) { Log ("- " + $m + " " + $p + " " + $bodyText + " -> NO HTTP RESPONSE (" + $_.Exception.GetBaseException().Message + ")") }
    return [pscustomobject]@{ Status = 0; Body = ""; Json = $null; Location = $null }
  }
  $txt = $resp.Content.ReadAsStringAsync().GetAwaiter().GetResult()
  $st = [int]$resp.StatusCode
  $j = $null
  if ($txt) { try { $j = ConvertFrom-Json -InputObject $txt } catch { $j = $null } }
  $loc = $null
  if ($resp.Headers.Location) { $loc = $resp.Headers.Location.OriginalString }
  if (-not $Quiet) {
    $verdict = "PASS"
    if ($st -ne $expect) { $script:fail++; $verdict = "FAIL (expected $expect)" }
    $shown = $txt; if ($shown.Length -gt 400) { $shown = $shown.Substring(0, 400) + "..." }
    Log ("- " + $m + " " + $p + " " + $bodyText + " -> " + $st + " " + $verdict)
    if ($loc) { Log ("    Location: " + $loc) }
    if ($shown) { Log ("    " + $shown) }
  }
  return [pscustomobject]@{ Status = $st; Body = $txt; Json = $j; Location = $loc }
}
function Reset-Data { Invoke-Sql @("-f", "docs/lab5-test-data.sql") | Out-Null }
function Resolve-Ids {
  $script:StuId = @{}; $script:EqId = @{}
  foreach ($x in @((Call GET "/api/v1/students" $null 200 -Quiet).Json)) { $script:StuId[$x.studentNumber] = $x.id }
  foreach ($x in @((Call GET "/api/v1/equipment" $null 200 -Quiet).Json)) { $script:EqId[$x.equipmentCode] = $x.id }
}
function Begin-Test([string]$id, [string]$title) {
  Log ""; Log "## $id - $title"; Log ("Date " + $today + ", checkout dates use today; due date " + $due + " (today + 2). Dataset reset from docs/lab5-test-data.sql.")
  Reset-Data; Resolve-Ids
}

function T01 {
  Begin-Test "T01" "Independent API reads"
  $before = Snap "before"
  $r = Call GET "/api/v1/equipment";                    Check "equipment lists 7 items" ((Cnt $r.Json) -eq 7)
  $r = Call GET "/api/v1/equipment?available=true";     $ids = @($r.Json | ForEach-Object { $_.id })
  Check "available=true excludes EQ-001/004/005" (-not ($ids -contains $EqId["EQ-001"] -or $ids -contains $EqId["EQ-004"] -or $ids -contains $EqId["EQ-005"]))
  Call GET "/api/v1/equipment?available=maybe" $null 400 | Out-Null
  $r = Call GET "/api/v1/students";                     Check "students lists 4" ((Cnt $r.Json) -eq 4)
  Call GET ("/api/v1/students/" + $StuId["ST-100"]) | Out-Null
  Call GET ("/api/v1/equipment/" + $EqId["EQ-001"]) | Out-Null
  $r = Call GET "/api/v1/borrowings";                   Check "borrowings lists 4" ((Cnt $r.Json) -eq 4)
  Call GET ("/api/v1/borrowings/" + @($r.Json)[0].id) | Out-Null
  $r = Call GET ("/api/v1/students/" + $StuId["ST-100"] + "/borrowings");  Check "S1 history has 2 (active + returned)" ((Cnt $r.Json) -eq 2)
  $r = Call GET ("/api/v1/equipment/" + $EqId["EQ-001"] + "/borrowings");  Check "E1 history has 1" ((Cnt $r.Json) -eq 1)
  $r = Call GET ("/api/v1/students/" + $StuId["ST-400"] + "/borrowings");  Check "S4 history is [] (200)" ((Cnt $r.Json) -eq 0)
  Call GET "/api/v1/students/999999" $null 404 | Out-Null
  Call GET "/api/v1/equipment/999999" $null 404 | Out-Null
  Call GET "/api/v1/borrowings/999999" $null 404 | Out-Null
  Call GET "/api/v1/no-such-route" $null 404 | Out-Null
  Call DELETE "/api/v1/students" $null 405 | Out-Null
  $r = Call GET "/openapi/v1.json"
  $ops = @($r.Json.paths.PSObject.Properties | ForEach-Object { $_.Value.PSObject.Properties | Where-Object { $_.Name -in @("get","post","put","patch","delete") } })
  Check "OpenAPI describes 16 operations" ($ops.Count -eq 16)
  Same $before (Snap "after") "T01 made no database change"
}

function T02 {
  Begin-Test "T02" "Student create/edit/eligibility"
  $s1 = $StuId["ST-100"]; $s2 = $StuId["ST-200"]; $e1 = $EqId["EQ-001"]; $e2 = $EqId["EQ-002"]
  Snap "before" | Out-Null
  $r = Call POST "/api/v1/students" @{ studentNumber = "ST-500"; fullName = "Eve Tan"; contact = $null } 201
  if ($r.Location) { Call GET $r.Location | Out-Null }
  $newId = $r.Json.id
  Call PUT ("/api/v1/students/" + $newId) @{ studentNumber = "ST-500"; fullName = "Eve T. Tan"; contact = "0917-000-0500" } 200 | Out-Null
  Call POST "/api/v1/students" @{ studentNumber = "ST-501"; fullName = "  "; contact = $null } 400 | Out-Null
  Call POST "/api/v1/students" @{ studentNumber = " st-100 "; fullName = "Dup Ada"; contact = $null } 409 | Out-Null
  Call PATCH ("/api/v1/students/" + $s1 + "/eligibility") @{ isEligible = $false } 200 | Out-Null
  Call PATCH ("/api/v1/students/" + $s1 + "/eligibility") @{ isEligible = $false } 200 | Out-Null
  Call POST "/api/v1/borrowings" @{ studentId = $s1; equipmentId = $e2; expectedReturnDate = $due } 409 | Out-Null
  $act = (Call GET ("/api/v1/students/" + $s1 + "/borrowings") $null 200 -Quiet).Json | Where-Object { $_.status -eq "Active" } | Select-Object -First 1
  Call POST ("/api/v1/borrowings/" + $act.id + "/return") @{} 200 | Out-Null
  Call PATCH ("/api/v1/students/" + $s1 + "/eligibility") @{ isEligible = $true } 200 | Out-Null
  Call POST "/api/v1/borrowings" @{ studentId = $s1; equipmentId = $e2; expectedReturnDate = $due } 201 | Out-Null
  Snap "after (one new student, edits saved, no duplicate/blank rows, S1 history kept)" | Out-Null
  Pause "Restart the API (Ctrl+C in the API window, start it again)."
  Call GET ("/api/v1/students/" + $newId) | Out-Null
  Snap "after API restart" | Out-Null
}

function T03 {
  Begin-Test "T03" "Equipment create/edit, protected fields"
  $e1 = $EqId["EQ-001"]; $e2 = $EqId["EQ-002"]
  Snap "before" | Out-Null
  $r = Call POST "/api/v1/equipment" @{ equipmentCode = "EQ-008"; name = "Mixer"; description = $null } 201
  Check "new item is available" ($r.Json.isAvailable -eq $true)
  if ($r.Location) { Call GET $r.Location | Out-Null }
  Call PUT ("/api/v1/equipment/" + $r.Json.id) @{ equipmentCode = "EQ-008"; name = "Audio Mixer"; description = "4-channel" } 200 | Out-Null
  Call PUT ("/api/v1/equipment/" + $e1) @{ equipmentCode = "EQ-001"; name = "Camera"; description = "DSLR body" } 200 | Out-Null
  Call PUT ("/api/v1/equipment/" + $e2) @{ equipmentCode = "EQ-002"; name = "  "; description = $null } 400 | Out-Null
  Call PUT ("/api/v1/equipment/" + $e2) @{ equipmentCode = " eq-001 "; name = "Laptop"; description = $null } 409 | Out-Null
  Call PUT ("/api/v1/equipment/" + $e1) @{ equipmentCode = "EQ-001"; name = "Camera"; description = $null; isAvailable = $true } 400 | Out-Null
  Snap "after (E1 still unavailable with its active borrowing; invalid requests changed nothing)" | Out-Null
  Pause "Restart the API (Ctrl+C in the API window, start it again)."
  Call GET ("/api/v1/equipment/" + $r.Json.id) | Out-Null
  Snap "after API restart" | Out-Null
}

function T04 {
  Begin-Test "T04" "Single borrow and return"
  $s2 = $StuId["ST-200"]; $s4 = $StuId["ST-400"]; $e1 = $EqId["EQ-001"]; $e2 = $EqId["EQ-002"]; $e3 = $EqId["EQ-003"]
  $before = Snap "before"
  $r = Call POST "/api/v1/borrowings" @{ studentId = $s4; equipmentId = $e2; expectedReturnDate = $due } 201
  $id = $r.Json.id
  if ($r.Location) { Call GET $r.Location | Out-Null }
  $afterIssue = Snap "after issue (one Active row, EQ-002 unavailable)"
  Call POST "/api/v1/borrowings" @{ studentId = $s2; equipmentId = $e3; expectedReturnDate = $due } 409 | Out-Null
  Call POST "/api/v1/borrowings" @{ studentId = $s4; equipmentId = $e1; expectedReturnDate = $due } 409 | Out-Null
  Call POST "/api/v1/borrowings" @{ studentId = $s4; equipmentId = 999999; expectedReturnDate = $due } 404 | Out-Null
  Call POST "/api/v1/borrowings" @{ studentId = $s4; equipmentId = $e3; expectedReturnDate = $today } 400 | Out-Null
  Same $afterIssue (Snap "after the four rejected requests") "rejected requests wrote nothing"
  $r = Call POST ("/api/v1/borrowings/" + $id + "/return") @{} 200
  $r = Call GET ("/api/v1/borrowings/" + $id);  Check "borrowing is Returned" ($r.Json.status -eq "Returned")
  Call POST ("/api/v1/borrowings/" + $id + "/return") @{} 409 | Out-Null
  Snap "after return and repeat return (same row Returned, EQ-002 available)" | Out-Null
  Pause "Restart the API (Ctrl+C in the API window, start it again)."
  $r = Call GET ("/api/v1/borrowings/" + $id);  Check "borrowing still Returned after restart" ($r.Json.status -eq "Returned")
  Snap "after API restart" | Out-Null
}

function T05 {
  Begin-Test "T05" "Multi-item checkout, limit, rollback"
  $s1 = $StuId["ST-100"]; $s2 = $StuId["ST-200"]; $s3 = $StuId["ST-300"]; $s4 = $StuId["ST-400"]
  $e1 = $EqId["EQ-001"]; $e2 = $EqId["EQ-002"]; $e6 = $EqId["EQ-006"]
  Log "### 1. S4 with E2 + E6"
  Snap "before" | Out-Null
  $r = Call POST "/api/v1/checkout-requests" @{ studentId = $s4; equipmentIds = @($e2, $e6); expectedReturnDate = $due } 201
  Check "two borrowings returned" ((Cnt $r.Json.borrowings) -eq 2)
  Snap "after (two Active rows, E2 and E6 unavailable)" | Out-Null
  Log "### 2a. S3 (2 active) + E2 via API-10: exactly three"
  Reset-Data; Resolve-Ids
  Call POST "/api/v1/borrowings" @{ studentId = $s3; equipmentId = $e2; expectedReturnDate = $due } 201 | Out-Null
  Snap "after 2a (one new row; S3 now has 3 active)" | Out-Null
  Log "### 2b. S1 (1 active) + E2/E6 via API-11: exactly three"
  Reset-Data; Resolve-Ids
  $r = Call POST "/api/v1/checkout-requests" @{ studentId = $s1; equipmentIds = @($e2, $e6); expectedReturnDate = $due } 201
  Check "two borrowings returned" ((Cnt $r.Json.borrowings) -eq 2)
  Snap "after 2b (two new rows; S1 now has 3 active)" | Out-Null
  Log "### 2c. S3 (2 active) + E2/E6 via API-11: over the limit"
  Reset-Data; Resolve-Ids
  $b = Snap "before 2c"
  Call POST "/api/v1/checkout-requests" @{ studentId = $s3; equipmentIds = @($e2, $e6); expectedReturnDate = $due } 409 | Out-Null
  Same $b (Snap "after 2c") "over-limit request wrote nothing"
  Log "### 3. Invalid requests, one at a time"
  Reset-Data; Resolve-Ids
  $b = Snap "before invalid requests"
  Call POST "/api/v1/checkout-requests" @{ studentId = $s4; equipmentIds = @($e2, $e2); expectedReturnDate = $due } 400 | Out-Null
  Call POST "/api/v1/checkout-requests" @{ studentId = $s4; equipmentIds = @($e2); expectedReturnDate = $due } 400 | Out-Null
  Call POST "/api/v1/checkout-requests" @{ studentId = $s4; equipmentIds = @($e1, $e2); expectedReturnDate = $due } 409 | Out-Null
  Call POST "/api/v1/checkout-requests" @{ studentId = $s2; equipmentIds = @($e2, $e6); expectedReturnDate = $due } 409 | Out-Null
  Call POST "/api/v1/checkout-requests" @{ studentId = $s4; equipmentIds = @($e2, 999999); expectedReturnDate = $due } 404 | Out-Null
  Call POST "/api/v1/checkout-requests" @{ studentId = $s4; equipmentIds = @($e2, $e6); expectedReturnDate = $today } 400 | Out-Null
  Same $b (Snap "after invalid requests") "no invalid request wrote anything"
  Log "### 4. Forced failure inside the transaction (disposable database only)"
  Reset-Data; Resolve-Ids
  Invoke-Sql @("-f", "docs/lab5-fault-injection.sql") | Out-Null
  $seqFile = Join-Path $env:TEMP "lab5-seq.sql"
  Set-Content -Path $seqFile -Encoding ASCII -Value "SELECT pg_sequence_last_value(pg_get_serial_sequence('""Borrowings""','Id')::regclass);"
  $seq1 = (Invoke-Sql @("-At", "-f", $seqFile)).Trim()
  $b = Snap "before failure (trigger installed)"
  Call POST "/api/v1/checkout-requests" @{ studentId = $s4; equipmentIds = @($e2, $e6); expectedReturnDate = $due } 500 | Out-Null
  $seq2 = (Invoke-Sql @("-At", "-f", $seqFile)).Trim()
  Log ("Borrowings id sequence before = " + $seq1 + ", after = " + $seq2)
  Check "a write was attempted before the failure (sequence advanced)" ([int64]$seq2 -gt [int64]$seq1)
  Same $b (Snap "after failure") "no partial rows or availability changes"
  Invoke-Sql @("-f", "docs/lab5-fault-cleanup.sql") | Out-Null
  $left = (Invoke-Sql @("-At", "-c", "SELECT count(*) FROM pg_trigger WHERE tgname='lab5_fail_checkout_test_trigger';")).Trim()
  Check "test trigger removed" ($left -eq "0")
}

function T06 {
  Begin-Test "T06" "Histories, search, filter, sort"
  $s1 = $StuId["ST-100"]; $s3 = $StuId["ST-300"]; $s4 = $StuId["ST-400"]; $e1 = $EqId["EQ-001"]; $e3 = $EqId["EQ-003"]
  $before = Snap "before"
  $r = Call GET ("/api/v1/students/" + $s1 + "/borrowings"); Check "S1: 2 rows" ((Cnt $r.Json) -eq 2)
  $r = Call GET ("/api/v1/students/" + $s4 + "/borrowings"); Check "S4: []" ((Cnt $r.Json) -eq 0)
  $r = Call GET ("/api/v1/equipment/" + $e1 + "/borrowings"); Check "E1: 1 row (Active)" ((Cnt $r.Json) -eq 1)
  $r = Call GET ("/api/v1/equipment/" + $e3 + "/borrowings"); Check "E3: 1 row (Returned)" ((Cnt $r.Json) -eq 1)
  Call GET "/api/v1/students/999999/borrowings" $null 404 | Out-Null
  Call GET "/api/v1/equipment/999999/borrowings" $null 404 | Out-Null
  $r = Call GET "/api/v1/borrowings?search=aDa";            Check "search 'aDa' (mixed case name) = 2" ((Cnt $r.Json) -eq 2)
  $r = Call GET "/api/v1/borrowings?search=st-300";         Check "search student number = 2" ((Cnt $r.Json) -eq 2)
  $r = Call GET "/api/v1/borrowings?search=%20projector%20"; Check "search equipment name, whitespace trimmed = 1" ((Cnt $r.Json) -eq 1)
  $r = Call GET "/api/v1/borrowings?search=micro";          Check "search equipment name 'micro' = 1" ((Cnt $r.Json) -eq 1)
  $r = Call GET "/api/v1/borrowings?status=Active";         Check "Active = 3" ((Cnt $r.Json) -eq 3)
  $r = Call GET "/api/v1/borrowings?status=Returned";       Check "Returned = 1" ((Cnt $r.Json) -eq 1)
  $r = Call GET "/api/v1/borrowings?status=All";            Check "All = 4" ((Cnt $r.Json) -eq 4)
  foreach ($field in @("borrowedDate", "expectedReturnDate")) {
    foreach ($dir in @("asc", "desc")) {
      $r = Call GET ("/api/v1/borrowings?sort=" + $field + "&direction=" + $dir)
      $vals = @($r.Json | ForEach-Object { $_.$field })
      $sorted = @($vals | Sort-Object); if ($dir -eq "desc") { [array]::Reverse($sorted) }
      Check ("sort " + $field + " " + $dir + " is ordered; ids = " + ((@($r.Json | ForEach-Object { $_.id })) -join ",")) (($vals -join ",") -eq ($sorted -join ","))
    }
  }
  $r = Call GET "/api/v1/borrowings?search=cara&status=Active&sort=expectedReturnDate&direction=desc"; Check "combined criteria = 2" ((Cnt $r.Json) -eq 2)
  $r = Call GET "/api/v1/borrowings?search=zzz";            Check "no match = [] with 200" ((Cnt $r.Json) -eq 0)
  Call GET "/api/v1/borrowings?status=Overdue" $null 400 | Out-Null
  Call GET "/api/v1/borrowings?sort=name" $null 400 | Out-Null
  $r = Call GET "/api/v1/borrowings";                       Check "cleared criteria restores 4" ((Cnt $r.Json) -eq 4)
  Same $before (Snap "after") "T06 made no database change"
}

function T08 {
  Log ""; Log "## T08 - unreachable API vs server/database error, recovery"
  Pause "STOP the API (Ctrl+C in the API window). Leave the desktop app closed."
  $r = Call GET "/api/v1/equipment" $null 200
  Check "no HTTP response while the API is stopped (status 0)" ($r.Status -eq 0)
  Pause "START the API with a WRONG database password: in the API window run  `$env:EQUIPMENTBORROWING_CONNECTION_STRING = (`$env:EQUIPMENTBORROWING_CONNECTION_STRING -replace 'Password=[^;]+','Password=wrong')  then  dotnet run --project src/EquipmentBorrowing.Api"
  $r = Call GET "/api/v1/equipment" $null 500
  Check "500 is a received response with code+message" ($r.Status -eq 500 -and $r.Json.code -and $r.Json.message)
  Check "500 body exposes no credentials or stack trace" ($r.Body -notmatch "Password|Host=|Username|   at ")
  Pause "RESTORE the real connection string in the API window (close it, open a new one, set the variable again) and start the API."
  $r = Call GET "/api/v1/equipment" $null 200
  Check "recovered: data from the database is readable again" ((Cnt $r.Json) -ge 1)
  Snap "after recovery (previously saved data still present)" | Out-Null
}

Log ("# Lab 5 acceptance transcript - " + (Get-Date -Format "yyyy-MM-dd HH:mm") + "  API " + $Api + "  database " + $Db)
try { foreach ($t in $Tests) { & $t } } catch { Log ("SCRIPT STOPPED: " + $_.Exception.Message); throw }
Log ""
if ($script:fail -eq 0) { Log "RESULT: all automated checks passed." } else { Log ("RESULT: " + $script:fail + " check(s) FAILED - see FAIL lines above (diagnose, fix, rerun that test).") }
Log ("Transcript saved to " + $log)
