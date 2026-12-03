using System.Net.Http.Json;
using System.Globalization;
using System.Text;
using System.Text.Json;
using EquipmentBorrowing.Client;
using EquipmentBorrowing.Contracts;
using Npgsql;

namespace EquipmentBorrowing.ApiTests;

public sealed class CatalogTests
{
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);

    [Fact]
    public async Task TC6_U01_Catalog_returns_seeded_equipment_and_empty_catalog_without_writes()
    {
        var connectionString = Environment.GetEnvironmentVariable("LAB6_TEST_CONNECTION_STRING");
        Assert.False(string.IsNullOrWhiteSpace(connectionString), "Set LAB6_TEST_CONNECTION_STRING to the isolated Lab 6 PostgreSQL database.");
        await using var connection = new NpgsqlConnection(connectionString);
        await connection.OpenAsync();
        var database = await new NpgsqlCommand("SELECT current_database()", connection).ExecuteScalarAsync();
        Assert.Equal("equipment_borrowing_lab6_test", database);

        var baseUrl = Environment.GetEnvironmentVariable("LAB6_API_BASE_URL");
        Assert.False(string.IsNullOrWhiteSpace(baseUrl), "Set LAB6_API_BASE_URL to the running API that uses this same Lab 6 database.");
        using var client = new HttpClient { BaseAddress = new Uri(baseUrl!) };

        await ResetFixtureAsync(connection);
        var seededBefore = await SnapshotFreshAsync(connectionString!);

        using var seededResponse = await client.GetAsync("api/v1/equipment");
        Assert.Equal(System.Net.HttpStatusCode.OK, seededResponse.StatusCode);
        var seeded = await seededResponse.Content.ReadFromJsonAsync<EquipmentDto[]>(JsonOptions);
        Assert.NotNull(seeded);
        Assert.Collection(seeded,
            item => AssertItem(item, 1, "EQ-001", "Camera", false),
            item => AssertItem(item, 2, "EQ-002", "Laptop", true),
            item => AssertItem(item, 3, "EQ-003", "Projector", true),
            item => AssertItem(item, 4, "EQ-004", "Tablet", false),
            item => AssertItem(item, 5, "EQ-005", "Microphone", false),
            item => AssertItem(item, 6, "EQ-006", "Tripod", true),
            item => AssertItem(item, 7, "EQ-007", "Speaker", true));
        Assert.Equal(seededBefore, await SnapshotFreshAsync(connectionString!));

        await EmptyFixtureAsync(connection);
        var emptyBefore = await SnapshotFreshAsync(connectionString!);

        using var emptyResponse = await client.GetAsync("api/v1/equipment");
        Assert.Equal(System.Net.HttpStatusCode.OK, emptyResponse.StatusCode);
        var empty = await emptyResponse.Content.ReadFromJsonAsync<EquipmentDto[]>(JsonOptions);
        Assert.NotNull(empty);
        Assert.Empty(empty);
        Assert.Equal(emptyBefore, await SnapshotFreshAsync(connectionString!));
    }

    [Fact]
    public async Task TC6_U02_Available_filter_includes_only_available_items_and_handles_none_available()
    {
        var connectionString = Environment.GetEnvironmentVariable("LAB6_TEST_CONNECTION_STRING");
        Assert.False(string.IsNullOrWhiteSpace(connectionString), "Set LAB6_TEST_CONNECTION_STRING to the isolated Lab 6 PostgreSQL database.");
        await using var connection = new NpgsqlConnection(connectionString);
        await connection.OpenAsync();
        var database = await new NpgsqlCommand("SELECT current_database()", connection).ExecuteScalarAsync();
        Assert.Equal("equipment_borrowing_lab6_test", database);

        var baseUrl = Environment.GetEnvironmentVariable("LAB6_API_BASE_URL");
        Assert.False(string.IsNullOrWhiteSpace(baseUrl), "Set LAB6_API_BASE_URL to the running API that uses this same Lab 6 database.");
        using var client = new HttpClient { BaseAddress = new Uri(baseUrl!) };

        await ResetFixtureAsync(connection);
        var seededBefore = await SnapshotFreshAsync(connectionString!);

        using var availableResponse = await client.GetAsync("api/v1/equipment?available=true");
        Assert.Equal(System.Net.HttpStatusCode.OK, availableResponse.StatusCode);
        var available = await availableResponse.Content.ReadFromJsonAsync<EquipmentDto[]>(JsonOptions);
        Assert.NotNull(available);
        Assert.Collection(available,
            item => AssertItem(item, 2, "EQ-002", "Laptop", true),
            item => AssertItem(item, 3, "EQ-003", "Projector", true),
            item => AssertItem(item, 6, "EQ-006", "Tripod", true),
            item => AssertItem(item, 7, "EQ-007", "Speaker", true));
        Assert.DoesNotContain(available, item => item.Id is 1 or 4 or 5);
        Assert.Equal(seededBefore, await SnapshotFreshAsync(connectionString!));

        await using (var command = new NpgsqlCommand("UPDATE \"Equipment\" SET \"IsAvailable\" = FALSE", connection))
            await command.ExecuteNonQueryAsync();
        var noneAvailableBefore = await SnapshotFreshAsync(connectionString!);

        using var noneAvailableResponse = await client.GetAsync("api/v1/equipment?available=true");
        Assert.Equal(System.Net.HttpStatusCode.OK, noneAvailableResponse.StatusCode);
        var noneAvailable = await noneAvailableResponse.Content.ReadFromJsonAsync<EquipmentDto[]>(JsonOptions);
        Assert.NotNull(noneAvailable);
        Assert.Empty(noneAvailable);
        Assert.Equal(noneAvailableBefore, await SnapshotFreshAsync(connectionString!));
    }

    [Fact]
    public async Task TC6_U03_Single_borrowing_returns_location_and_persists_active_record()
    {
        var connectionString = Environment.GetEnvironmentVariable("LAB6_TEST_CONNECTION_STRING");
        Assert.False(string.IsNullOrWhiteSpace(connectionString), "Set LAB6_TEST_CONNECTION_STRING to the isolated Lab 6 PostgreSQL database.");
        await using var connection = new NpgsqlConnection(connectionString);
        await connection.OpenAsync();
        var database = await new NpgsqlCommand("SELECT current_database()", connection).ExecuteScalarAsync();
        Assert.Equal("equipment_borrowing_lab6_test", database);

        var baseUrl = Environment.GetEnvironmentVariable("LAB6_API_BASE_URL");
        Assert.False(string.IsNullOrWhiteSpace(baseUrl), "Set LAB6_API_BASE_URL to the running API that uses this same Lab 6 database.");
        using var client = new HttpClient { BaseAddress = new Uri(baseUrl!) };

        await ResetFixtureAsync(connection);
        var today = Lab6TestDate;
        var expectedReturnDate = today.AddDays(2);
        var before = await SnapshotFreshAsync(connectionString!);
        using var createResponse = await client.PostAsJsonAsync("api/v1/borrowings",
            new CreateBorrowingRequest(4, 2, expectedReturnDate), JsonOptions);
        Assert.Equal(System.Net.HttpStatusCode.Created, createResponse.StatusCode);
        Assert.NotNull(createResponse.Headers.Location);

        var created = await createResponse.Content.ReadFromJsonAsync<BorrowingDto>(JsonOptions);
        Assert.NotNull(created);
        Assert.True(created.Id > 0);
        Assert.Equal(4, created.StudentId);
        Assert.Equal(2, created.EquipmentId);
        Assert.Equal(today, created.BorrowedDate);
        Assert.Equal(expectedReturnDate, created.ExpectedReturnDate);
        Assert.Null(created.ReturnedDate);
        Assert.Equal("Active", created.Status);
        Assert.Equal("Dani Ong", created.StudentName);
        Assert.Equal("Laptop", created.EquipmentName);
        Assert.EndsWith($"/api/v1/borrowings/{created.Id}", createResponse.Headers.Location!.ToString(), StringComparison.OrdinalIgnoreCase);

        using var getResponse = await client.GetAsync(createResponse.Headers.Location);
        Assert.Equal(System.Net.HttpStatusCode.OK, getResponse.StatusCode);
        var retrieved = await getResponse.Content.ReadFromJsonAsync<BorrowingDto>(JsonOptions);
        Assert.Equal(created, retrieved);

        await AssertPersistedBorrowingAsync(connectionString!, created.Id, today, expectedReturnDate);
        Assert.NotEqual(before, await SnapshotFreshAsync(connectionString!));
    }

    [Fact]
    public async Task TC6_U04_Active_borrowings_return_exact_active_records_and_related_names()
    {
        var connectionString = Environment.GetEnvironmentVariable("LAB6_TEST_CONNECTION_STRING");
        Assert.False(string.IsNullOrWhiteSpace(connectionString), "Set LAB6_TEST_CONNECTION_STRING to the isolated Lab 6 PostgreSQL database.");
        await using var connection = new NpgsqlConnection(connectionString);
        await connection.OpenAsync();
        var database = await new NpgsqlCommand("SELECT current_database()", connection).ExecuteScalarAsync();
        Assert.Equal("equipment_borrowing_lab6_test", database);

        var baseUrl = Environment.GetEnvironmentVariable("LAB6_API_BASE_URL");
        Assert.False(string.IsNullOrWhiteSpace(baseUrl), "Set LAB6_API_BASE_URL to the running API that uses this same Lab 6 database.");
        using var client = new HttpClient { BaseAddress = new Uri(baseUrl!) };

        await ResetFixtureAsync(connection);
        var before = await SnapshotFreshAsync(connectionString!);

        using var response = await client.GetAsync("api/v1/borrowings?status=Active");
        Assert.Equal(System.Net.HttpStatusCode.OK, response.StatusCode);
        var active = await response.Content.ReadFromJsonAsync<BorrowingDto[]>(JsonOptions);
        Assert.NotNull(active);
        Assert.Collection(active,
            borrowing => AssertBorrowing(borrowing, 1, 1, 1, "Ada Cruz", "Camera"),
            borrowing => AssertBorrowing(borrowing, 3, 3, 4, "Cara Lim", "Tablet"),
            borrowing => AssertBorrowing(borrowing, 4, 3, 5, "Cara Lim", "Microphone"));
        Assert.DoesNotContain(active, borrowing => borrowing.EquipmentId == 3);
        Assert.Equal(before, await SnapshotFreshAsync(connectionString!));
    }

    [Fact]
    public async Task TC6_U05_Return_preserves_history_and_rejects_repeat_without_changes()
    {
        var connectionString = Environment.GetEnvironmentVariable("LAB6_TEST_CONNECTION_STRING");
        Assert.False(string.IsNullOrWhiteSpace(connectionString), "Set LAB6_TEST_CONNECTION_STRING to the isolated Lab 6 PostgreSQL database.");
        await using var connection = new NpgsqlConnection(connectionString);
        await connection.OpenAsync();
        var database = await new NpgsqlCommand("SELECT current_database()", connection).ExecuteScalarAsync();
        Assert.Equal("equipment_borrowing_lab6_test", database);

        var baseUrl = Environment.GetEnvironmentVariable("LAB6_API_BASE_URL");
        Assert.False(string.IsNullOrWhiteSpace(baseUrl), "Set LAB6_API_BASE_URL to the running API that uses this same Lab 6 database.");
        using var client = new HttpClient { BaseAddress = new Uri(baseUrl!) };

        await ResetFixtureAsync(connection);
        var today = Lab6TestDate;
        var before = await SnapshotFreshAsync(connectionString!);

        using var returnResponse = await client.PostAsJsonAsync("api/v1/borrowings/1/return", new ReturnRequest(), JsonOptions);
        Assert.Equal(System.Net.HttpStatusCode.OK, returnResponse.StatusCode);
        var returned = await returnResponse.Content.ReadFromJsonAsync<BorrowingDto>(JsonOptions);
        Assert.NotNull(returned);
        Assert.Equal(1, returned.Id);
        Assert.Equal(1, returned.StudentId);
        Assert.Equal(1, returned.EquipmentId);
        Assert.Equal("Ada Cruz", returned.StudentName);
        Assert.Equal("Camera", returned.EquipmentName);
        Assert.Equal(today, returned.ReturnedDate);
        Assert.Equal("Returned", returned.Status);
        Assert.Equal(today.AddDays(-9), returned.BorrowedDate);
        Assert.Equal(today.AddDays(-1), returned.ExpectedReturnDate);

        using var detailResponse = await client.GetAsync("api/v1/borrowings/1");
        Assert.Equal(System.Net.HttpStatusCode.OK, detailResponse.StatusCode);
        var detail = await detailResponse.Content.ReadFromJsonAsync<BorrowingDto>(JsonOptions);
        Assert.Equal(returned, detail);
        var afterFirstReturn = await SnapshotFreshAsync(connectionString!);
        Assert.NotEqual(before, afterFirstReturn);

        using var repeatResponse = await client.PostAsJsonAsync("api/v1/borrowings/1/return", new ReturnRequest(), JsonOptions);
        Assert.Equal(System.Net.HttpStatusCode.Conflict, repeatResponse.StatusCode);
        Assert.Equal(afterFirstReturn, await SnapshotFreshAsync(connectionString!));
        await AssertPersistedReturnAsync(connectionString!, today);
    }

    [Fact]
    public async Task TC6_U06_Multi_item_checkout_creates_both_records_and_updates_both_items()
    {
        var connectionString = Environment.GetEnvironmentVariable("LAB6_TEST_CONNECTION_STRING");
        Assert.False(string.IsNullOrWhiteSpace(connectionString), "Set LAB6_TEST_CONNECTION_STRING to the isolated Lab 6 PostgreSQL database.");
        await using var connection = new NpgsqlConnection(connectionString);
        await connection.OpenAsync();
        var database = await new NpgsqlCommand("SELECT current_database()", connection).ExecuteScalarAsync();
        Assert.Equal("equipment_borrowing_lab6_test", database);

        var baseUrl = Environment.GetEnvironmentVariable("LAB6_API_BASE_URL");
        Assert.False(string.IsNullOrWhiteSpace(baseUrl), "Set LAB6_API_BASE_URL to the running API that uses this same Lab 6 database.");
        using var client = new HttpClient { BaseAddress = new Uri(baseUrl!) };

        await ResetFixtureAsync(connection);
        var today = Lab6TestDate;
        var expectedReturnDate = today.AddDays(2);
        var before = await SnapshotFreshAsync(connectionString!);

        using var response = await client.PostAsJsonAsync("api/v1/checkout-requests",
            new CheckoutRequest(4, [2, 6], expectedReturnDate), JsonOptions);
        Assert.Equal(System.Net.HttpStatusCode.Created, response.StatusCode);
        var checkout = await response.Content.ReadFromJsonAsync<CheckoutResponse>(JsonOptions);
        Assert.NotNull(checkout);
        Assert.Equal(2, checkout.Borrowings.Count);
        Assert.Equal(2, checkout.Borrowings.Select(b => b.Id).Distinct().Count());
        Assert.Equal(new[] { 2, 6 }, checkout.Borrowings.Select(b => b.EquipmentId).Order().ToArray());
        Assert.All(checkout.Borrowings, borrowing =>
        {
            Assert.True(borrowing.Id > 0);
            Assert.Equal(4, borrowing.StudentId);
            Assert.Equal(today, borrowing.BorrowedDate);
            Assert.Equal(expectedReturnDate, borrowing.ExpectedReturnDate);
            Assert.Null(borrowing.ReturnedDate);
            Assert.Equal("Active", borrowing.Status);
            Assert.Equal("Dani Ong", borrowing.StudentName);
        });
        Assert.Equal("Laptop", checkout.Borrowings.Single(b => b.EquipmentId == 2).EquipmentName);
        Assert.Equal("Tripod", checkout.Borrowings.Single(b => b.EquipmentId == 6).EquipmentName);

        await AssertPersistedCheckoutAsync(connectionString!, checkout.Borrowings.Select(b => b.Id), today, expectedReturnDate);
        Assert.NotEqual(before, await SnapshotFreshAsync(connectionString!));
    }

    [Fact]
    public async Task TC6_U07_Student_history_returns_active_returned_empty_and_missing_results()
    {
        var connectionString = Environment.GetEnvironmentVariable("LAB6_TEST_CONNECTION_STRING");
        Assert.False(string.IsNullOrWhiteSpace(connectionString), "Set LAB6_TEST_CONNECTION_STRING to the isolated Lab 6 PostgreSQL database.");
        await using var connection = new NpgsqlConnection(connectionString);
        await connection.OpenAsync();
        var database = await new NpgsqlCommand("SELECT current_database()", connection).ExecuteScalarAsync();
        Assert.Equal("equipment_borrowing_lab6_test", database);

        var baseUrl = Environment.GetEnvironmentVariable("LAB6_API_BASE_URL");
        Assert.False(string.IsNullOrWhiteSpace(baseUrl), "Set LAB6_API_BASE_URL to the running API that uses this same Lab 6 database.");
        using var client = new HttpClient { BaseAddress = new Uri(baseUrl!) };

        await ResetFixtureAsync(connection);
        var today = Lab6TestDate;
        var before = await SnapshotFreshAsync(connectionString!);

        using var historyResponse = await client.GetAsync("api/v1/students/1/borrowings");
        Assert.Equal(System.Net.HttpStatusCode.OK, historyResponse.StatusCode);
        var history = await historyResponse.Content.ReadFromJsonAsync<BorrowingDto[]>(JsonOptions);
        Assert.NotNull(history);
        Assert.Collection(history,
            borrowing =>
            {
                Assert.Equal(2, borrowing.Id);
                Assert.Equal(1, borrowing.StudentId);
                Assert.Equal(3, borrowing.EquipmentId);
                Assert.Equal("Ada Cruz", borrowing.StudentName);
                Assert.Equal("Projector", borrowing.EquipmentName);
                Assert.Equal(today.AddDays(-8), borrowing.BorrowedDate);
                Assert.Equal(today.AddDays(2), borrowing.ExpectedReturnDate);
                Assert.Equal(today.AddDays(-2), borrowing.ReturnedDate);
                Assert.Equal("Returned", borrowing.Status);
            },
            borrowing =>
            {
                Assert.Equal(1, borrowing.Id);
                Assert.Equal(1, borrowing.StudentId);
                Assert.Equal(1, borrowing.EquipmentId);
                Assert.Equal("Ada Cruz", borrowing.StudentName);
                Assert.Equal("Camera", borrowing.EquipmentName);
                Assert.Equal(today.AddDays(-9), borrowing.BorrowedDate);
                Assert.Equal(today.AddDays(-1), borrowing.ExpectedReturnDate);
                Assert.Null(borrowing.ReturnedDate);
                Assert.Equal("Active", borrowing.Status);
            });

        using var emptyResponse = await client.GetAsync("api/v1/students/4/borrowings");
        Assert.Equal(System.Net.HttpStatusCode.OK, emptyResponse.StatusCode);
        var empty = await emptyResponse.Content.ReadFromJsonAsync<BorrowingDto[]>(JsonOptions);
        Assert.NotNull(empty);
        Assert.Empty(empty);

        using var missingResponse = await client.GetAsync("api/v1/students/999999/borrowings");
        Assert.Equal(System.Net.HttpStatusCode.NotFound, missingResponse.StatusCode);
        Assert.Equal(before, await SnapshotFreshAsync(connectionString!));
    }

    [Fact]
    public async Task TC6_U08_Equipment_history_returns_related_active_returned_empty_and_missing_results()
    {
        var connectionString = Environment.GetEnvironmentVariable("LAB6_TEST_CONNECTION_STRING");
        Assert.False(string.IsNullOrWhiteSpace(connectionString), "Set LAB6_TEST_CONNECTION_STRING to the isolated Lab 6 PostgreSQL database.");
        await using var connection = new NpgsqlConnection(connectionString);
        await connection.OpenAsync();
        var database = await new NpgsqlCommand("SELECT current_database()", connection).ExecuteScalarAsync();
        Assert.Equal("equipment_borrowing_lab6_test", database);

        var baseUrl = Environment.GetEnvironmentVariable("LAB6_API_BASE_URL");
        Assert.False(string.IsNullOrWhiteSpace(baseUrl), "Set LAB6_API_BASE_URL to the running API that uses this same Lab 6 database.");
        using var client = new HttpClient { BaseAddress = new Uri(baseUrl!) };

        await ResetFixtureAsync(connection);
        var today = Lab6TestDate;
        var before = await SnapshotFreshAsync(connectionString!);

        using var activeResponse = await client.GetAsync("api/v1/equipment/1/borrowings");
        Assert.Equal(System.Net.HttpStatusCode.OK, activeResponse.StatusCode);
        var activeHistory = await activeResponse.Content.ReadFromJsonAsync<BorrowingDto[]>(JsonOptions);
        Assert.NotNull(activeHistory);
        Assert.Collection(activeHistory, borrowing =>
        {
            Assert.Equal(1, borrowing.Id);
            Assert.Equal(1, borrowing.StudentId);
            Assert.Equal(1, borrowing.EquipmentId);
            Assert.Equal("Ada Cruz", borrowing.StudentName);
            Assert.Equal("Camera", borrowing.EquipmentName);
            Assert.Equal(today.AddDays(-9), borrowing.BorrowedDate);
            Assert.Equal(today.AddDays(-1), borrowing.ExpectedReturnDate);
            Assert.Null(borrowing.ReturnedDate);
            Assert.Equal("Active", borrowing.Status);
        });

        using var returnedResponse = await client.GetAsync("api/v1/equipment/3/borrowings");
        Assert.Equal(System.Net.HttpStatusCode.OK, returnedResponse.StatusCode);
        var returnedHistory = await returnedResponse.Content.ReadFromJsonAsync<BorrowingDto[]>(JsonOptions);
        Assert.NotNull(returnedHistory);
        Assert.Collection(returnedHistory, borrowing =>
        {
            Assert.Equal(2, borrowing.Id);
            Assert.Equal(1, borrowing.StudentId);
            Assert.Equal(3, borrowing.EquipmentId);
            Assert.Equal("Ada Cruz", borrowing.StudentName);
            Assert.Equal("Projector", borrowing.EquipmentName);
            Assert.Equal(today.AddDays(-8), borrowing.BorrowedDate);
            Assert.Equal(today.AddDays(2), borrowing.ExpectedReturnDate);
            Assert.Equal(today.AddDays(-2), borrowing.ReturnedDate);
            Assert.Equal("Returned", borrowing.Status);
        });

        using var emptyResponse = await client.GetAsync("api/v1/equipment/2/borrowings");
        Assert.Equal(System.Net.HttpStatusCode.OK, emptyResponse.StatusCode);
        var empty = await emptyResponse.Content.ReadFromJsonAsync<BorrowingDto[]>(JsonOptions);
        Assert.NotNull(empty);
        Assert.Empty(empty);

        using var missingResponse = await client.GetAsync("api/v1/equipment/999999/borrowings");
        Assert.Equal(System.Net.HttpStatusCode.NotFound, missingResponse.StatusCode);
        Assert.Equal(before, await SnapshotFreshAsync(connectionString!));
    }

    [Fact]
    public async Task TC6_U09_Search_filters_sorting_combination_reset_and_ties_are_deterministic()
    {
        var connectionString = Environment.GetEnvironmentVariable("LAB6_TEST_CONNECTION_STRING");
        Assert.False(string.IsNullOrWhiteSpace(connectionString), "Set LAB6_TEST_CONNECTION_STRING to the isolated Lab 6 PostgreSQL database.");
        await using var connection = new NpgsqlConnection(connectionString);
        await connection.OpenAsync();
        var database = await new NpgsqlCommand("SELECT current_database()", connection).ExecuteScalarAsync();
        Assert.Equal("equipment_borrowing_lab6_test", database);

        var baseUrl = Environment.GetEnvironmentVariable("LAB6_API_BASE_URL");
        Assert.False(string.IsNullOrWhiteSpace(baseUrl), "Set LAB6_API_BASE_URL to the running API that uses this same Lab 6 database.");
        using var client = new HttpClient { BaseAddress = new Uri(baseUrl!) };

        await ResetFixtureAsync(connection);
        var before = await SnapshotFreshAsync(connectionString!);

        await AssertBorrowingIdsAsync(client, "api/v1/borrowings?search=aDa", [1, 2]);
        await AssertBorrowingIdsAsync(client, "api/v1/borrowings?search=sT-300", [3, 4]);
        await AssertBorrowingIdsAsync(client, "api/v1/borrowings?search=%20MiCrO%20", [4]);

        await AssertBorrowingIdsAsync(client, "api/v1/borrowings?status=Active", [1, 3, 4]);
        await AssertBorrowingIdsAsync(client, "api/v1/borrowings?status=Returned", [2]);
        await AssertBorrowingIdsAsync(client, "api/v1/borrowings?status=All", [1, 2, 3, 4]);

        await AssertBorrowingIdsAsync(client, "api/v1/borrowings?sort=borrowedDate&direction=asc", [1, 2, 3, 4]);
        await AssertBorrowingIdsAsync(client, "api/v1/borrowings?sort=borrowedDate&direction=desc", [4, 3, 2, 1]);
        await AssertBorrowingIdsAsync(client, "api/v1/borrowings?sort=expectedReturnDate&direction=asc", [1, 2, 3, 4]);
        await AssertBorrowingIdsAsync(client, "api/v1/borrowings?sort=expectedReturnDate&direction=desc", [4, 3, 2, 1]);

        await AssertBorrowingIdsAsync(client,
            "api/v1/borrowings?search=cArA&status=Active&sort=expectedReturnDate&direction=desc", [4, 3]);
        await AssertBorrowingIdsAsync(client, "api/v1/borrowings?search=no-such-record", []);
        await AssertBorrowingIdsAsync(client, "api/v1/borrowings", [1, 2, 3, 4]);

        Assert.Equal(before, await SnapshotFreshAsync(connectionString!));
    }

    [Fact]
    public async Task TC6_U12_Register_student_returns_location_defaults_and_durable_row()
    {
        var connectionString = Environment.GetEnvironmentVariable("LAB6_TEST_CONNECTION_STRING");
        Assert.False(string.IsNullOrWhiteSpace(connectionString), "Set LAB6_TEST_CONNECTION_STRING to the isolated Lab 6 PostgreSQL database.");
        await using var connection = new NpgsqlConnection(connectionString);
        await connection.OpenAsync();
        var database = await new NpgsqlCommand("SELECT current_database()", connection).ExecuteScalarAsync();
        Assert.Equal("equipment_borrowing_lab6_test", database);

        var baseUrl = Environment.GetEnvironmentVariable("LAB6_API_BASE_URL");
        Assert.False(string.IsNullOrWhiteSpace(baseUrl), "Set LAB6_API_BASE_URL to the running API that uses this same Lab 6 database.");
        using var client = new HttpClient { BaseAddress = new Uri(baseUrl!) };

        await ResetFixtureAsync(connection);
        var before = await SnapshotFreshAsync(connectionString!);
        const string studentNumber = "ST-500";
        const string fullName = "TC6 Test Student";
        using var createResponse = await client.PostAsJsonAsync("api/v1/students",
            new CreateStudentRequest(studentNumber, fullName, null), JsonOptions);
        Assert.Equal(System.Net.HttpStatusCode.Created, createResponse.StatusCode);
        Assert.NotNull(createResponse.Headers.Location);

        var created = await createResponse.Content.ReadFromJsonAsync<StudentDto>(JsonOptions);
        Assert.NotNull(created);
        Assert.True(created.Id > 0);
        Assert.Equal(studentNumber, created.StudentNumber);
        Assert.Equal(fullName, created.FullName);
        Assert.Null(created.Contact);
        Assert.True(created.IsEligible);
        Assert.EndsWith($"/api/v1/students/{created.Id}", createResponse.Headers.Location!.ToString(), StringComparison.OrdinalIgnoreCase);

        using var getResponse = await client.GetAsync(createResponse.Headers.Location);
        Assert.Equal(System.Net.HttpStatusCode.OK, getResponse.StatusCode);
        var retrieved = await getResponse.Content.ReadFromJsonAsync<StudentDto>(JsonOptions);
        Assert.Equal(created, retrieved);

        await AssertPersistedStudentAsync(connectionString!, created.Id, studentNumber, fullName);
        Assert.NotEqual(before, await SnapshotFreshAsync(connectionString!));
    }

    [Fact]
    public async Task TC6_U13_Update_student_keeps_identity_and_borrowing_relationships()
    {
        var connectionString = Environment.GetEnvironmentVariable("LAB6_TEST_CONNECTION_STRING");
        Assert.False(string.IsNullOrWhiteSpace(connectionString), "Set LAB6_TEST_CONNECTION_STRING to the isolated Lab 6 PostgreSQL database.");
        await using var connection = new NpgsqlConnection(connectionString);
        await connection.OpenAsync();
        var database = await new NpgsqlCommand("SELECT current_database()", connection).ExecuteScalarAsync();
        Assert.Equal("equipment_borrowing_lab6_test", database);

        var baseUrl = Environment.GetEnvironmentVariable("LAB6_API_BASE_URL");
        Assert.False(string.IsNullOrWhiteSpace(baseUrl), "Set LAB6_API_BASE_URL to the running API that uses this same Lab 6 database.");
        using var client = new HttpClient { BaseAddress = new Uri(baseUrl!) };

        await ResetFixtureAsync(connection);
        var before = await SnapshotFreshAsync(connectionString!);

        using var searchResponse = await client.GetAsync("api/v1/students?search=ST-100");
        Assert.Equal(System.Net.HttpStatusCode.OK, searchResponse.StatusCode);
        var searchResults = await searchResponse.Content.ReadFromJsonAsync<StudentDto[]>(JsonOptions);
        Assert.NotNull(searchResults);
        Assert.Contains(searchResults, student => student.Id == 1 && student.StudentNumber == "ST-100");

        using var noMatchResponse = await client.GetAsync("api/v1/students?search=NO-SUCH-STUDENT");
        Assert.Equal(System.Net.HttpStatusCode.OK, noMatchResponse.StatusCode);
        var noMatches = await noMatchResponse.Content.ReadFromJsonAsync<StudentDto[]>(JsonOptions);
        Assert.NotNull(noMatches);
        Assert.Empty(noMatches);

        using var getResponse = await client.GetAsync("api/v1/students/1");
        Assert.Equal(System.Net.HttpStatusCode.OK, getResponse.StatusCode);
        var original = await getResponse.Content.ReadFromJsonAsync<StudentDto>(JsonOptions);
        Assert.NotNull(original);
        Assert.Equal("ST-100", original.StudentNumber);
        Assert.Equal("Ada Cruz", original.FullName);

        using var updateResponse = await client.PutAsJsonAsync("api/v1/students/1",
            new UpdateStudentRequest("ST-100", "Ada Cruz Updated", "555-0100"), JsonOptions);
        Assert.Equal(System.Net.HttpStatusCode.OK, updateResponse.StatusCode);
        var updated = await updateResponse.Content.ReadFromJsonAsync<StudentDto>(JsonOptions);
        Assert.NotNull(updated);
        Assert.Equal(original.Id, updated.Id);
        Assert.Equal("ST-100", updated.StudentNumber);
        Assert.Equal("Ada Cruz Updated", updated.FullName);
        Assert.Equal("555-0100", updated.Contact);
        Assert.Equal(original.IsEligible, updated.IsEligible);

        using var updatedSearchResponse = await client.GetAsync("api/v1/students?search=ST-100");
        Assert.Equal(System.Net.HttpStatusCode.OK, updatedSearchResponse.StatusCode);
        var updatedSearch = await updatedSearchResponse.Content.ReadFromJsonAsync<StudentDto[]>(JsonOptions);
        Assert.NotNull(updatedSearch);
        Assert.Contains(updatedSearch, student => student == updated);

        using var historyResponse = await client.GetAsync("api/v1/students/1/borrowings");
        Assert.Equal(System.Net.HttpStatusCode.OK, historyResponse.StatusCode);
        var history = await historyResponse.Content.ReadFromJsonAsync<BorrowingDto[]>(JsonOptions);
        Assert.NotNull(history);
        Assert.Collection(history,
            borrowing =>
            {
                Assert.Equal(2, borrowing.Id);
                Assert.Equal(1, borrowing.StudentId);
                Assert.Equal(3, borrowing.EquipmentId);
                Assert.Equal("Ada Cruz Updated", borrowing.StudentName);
                Assert.Equal("Returned", borrowing.Status);
            },
            borrowing =>
            {
                Assert.Equal(1, borrowing.Id);
                Assert.Equal(1, borrowing.StudentId);
                Assert.Equal(1, borrowing.EquipmentId);
                Assert.Equal("Ada Cruz Updated", borrowing.StudentName);
                Assert.Equal("Active", borrowing.Status);
            });

        await AssertStudentRelationshipsPersistedAsync(connectionString!, updated.Id);
        Assert.NotEqual(before, await SnapshotFreshAsync(connectionString!));
    }

    [Fact]
    public async Task TC6_U14_Eligibility_restriction_return_reenable_and_issue_follow_rules()
    {
        var connectionString = Environment.GetEnvironmentVariable("LAB6_TEST_CONNECTION_STRING");
        Assert.False(string.IsNullOrWhiteSpace(connectionString), "Set LAB6_TEST_CONNECTION_STRING to the isolated Lab 6 PostgreSQL database.");
        await using var connection = new NpgsqlConnection(connectionString);
        await connection.OpenAsync();
        var database = await new NpgsqlCommand("SELECT current_database()", connection).ExecuteScalarAsync();
        Assert.Equal("equipment_borrowing_lab6_test", database);

        var baseUrl = Environment.GetEnvironmentVariable("LAB6_API_BASE_URL");
        Assert.False(string.IsNullOrWhiteSpace(baseUrl), "Set LAB6_API_BASE_URL to the running API that uses this same Lab 6 database.");
        using var client = new HttpClient { BaseAddress = new Uri(baseUrl!) };

        await ResetFixtureAsync(connection);
        var today = Lab6TestDate;
        var expectedReturnDate = today.AddDays(2);
        var before = await SnapshotFreshAsync(connectionString!);

        using var restrictResponse = await client.PatchAsJsonAsync("api/v1/students/1/eligibility", new EligibilityRequest(false), JsonOptions);
        Assert.Equal(System.Net.HttpStatusCode.OK, restrictResponse.StatusCode);
        var restricted = await restrictResponse.Content.ReadFromJsonAsync<StudentDto>(JsonOptions);
        Assert.NotNull(restricted);
        Assert.False(restricted.IsEligible);

        var afterRestriction = await SnapshotFreshAsync(connectionString!);
        using var rejectedBorrowResponse = await client.PostAsJsonAsync("api/v1/borrowings",
            new CreateBorrowingRequest(1, 2, expectedReturnDate), JsonOptions);
        Assert.Equal(System.Net.HttpStatusCode.Conflict, rejectedBorrowResponse.StatusCode);
        Assert.Equal(afterRestriction, await SnapshotFreshAsync(connectionString!));

        using var returnResponse = await client.PostAsJsonAsync("api/v1/borrowings/1/return", new ReturnRequest(), JsonOptions);
        Assert.Equal(System.Net.HttpStatusCode.OK, returnResponse.StatusCode);
        var returned = await returnResponse.Content.ReadFromJsonAsync<BorrowingDto>(JsonOptions);
        Assert.NotNull(returned);
        Assert.Equal(1, returned.Id);
        Assert.Equal(1, returned.StudentId);
        Assert.Equal(1, returned.EquipmentId);
        Assert.Equal(today, returned.ReturnedDate);
        Assert.Equal("Returned", returned.Status);

        using var permitResponse = await client.PatchAsJsonAsync("api/v1/students/1/eligibility", new EligibilityRequest(true), JsonOptions);
        Assert.Equal(System.Net.HttpStatusCode.OK, permitResponse.StatusCode);
        var permitted = await permitResponse.Content.ReadFromJsonAsync<StudentDto>(JsonOptions);
        Assert.NotNull(permitted);
        Assert.True(permitted.IsEligible);

        using var borrowResponse = await client.PostAsJsonAsync("api/v1/borrowings",
            new CreateBorrowingRequest(1, 2, expectedReturnDate), JsonOptions);
        Assert.Equal(System.Net.HttpStatusCode.Created, borrowResponse.StatusCode);
        var newBorrowing = await borrowResponse.Content.ReadFromJsonAsync<BorrowingDto>(JsonOptions);
        Assert.NotNull(newBorrowing);
        Assert.True(newBorrowing.Id > 0);
        Assert.Equal(1, newBorrowing.StudentId);
        Assert.Equal(2, newBorrowing.EquipmentId);
        Assert.Equal(today, newBorrowing.BorrowedDate);
        Assert.Equal(expectedReturnDate, newBorrowing.ExpectedReturnDate);
        Assert.Equal("Active", newBorrowing.Status);
        Assert.Null(newBorrowing.ReturnedDate);

        await AssertEligibilityTransitionPersistedAsync(connectionString!, newBorrowing.Id, today);
        Assert.NotEqual(before, await SnapshotFreshAsync(connectionString!));
    }

    [Fact]
    public async Task TC6_U15_Register_equipment_returns_location_available_default_and_rejects_duplicate()
    {
        var connectionString = Environment.GetEnvironmentVariable("LAB6_TEST_CONNECTION_STRING");
        Assert.False(string.IsNullOrWhiteSpace(connectionString), "Set LAB6_TEST_CONNECTION_STRING to the isolated Lab 6 PostgreSQL database.");
        await using var connection = new NpgsqlConnection(connectionString);
        await connection.OpenAsync();
        var database = await new NpgsqlCommand("SELECT current_database()", connection).ExecuteScalarAsync();
        Assert.Equal("equipment_borrowing_lab6_test", database);

        var baseUrl = Environment.GetEnvironmentVariable("LAB6_API_BASE_URL");
        Assert.False(string.IsNullOrWhiteSpace(baseUrl), "Set LAB6_API_BASE_URL to the running API that uses this same Lab 6 database.");
        using var client = new HttpClient { BaseAddress = new Uri(baseUrl!) };

        await ResetFixtureAsync(connection);
        var before = await SnapshotFreshAsync(connectionString!);
        const string equipmentCode = "EQ-008";
        const string name = "TC6 Test Webcam";
        using var createResponse = await client.PostAsJsonAsync("api/v1/equipment",
            new CreateEquipmentRequest(equipmentCode, name, null, null), JsonOptions);
        Assert.Equal(System.Net.HttpStatusCode.Created, createResponse.StatusCode);
        Assert.NotNull(createResponse.Headers.Location);

        var created = await createResponse.Content.ReadFromJsonAsync<EquipmentDto>(JsonOptions);
        Assert.NotNull(created);
        Assert.True(created.Id > 0);
        Assert.Equal(equipmentCode, created.EquipmentCode);
        Assert.Equal(name, created.Name);
        Assert.Null(created.Description);
        Assert.True(created.IsAvailable);
        Assert.EndsWith($"/api/v1/equipment/{created.Id}", createResponse.Headers.Location!.ToString(), StringComparison.OrdinalIgnoreCase);

        using var getResponse = await client.GetAsync(createResponse.Headers.Location);
        Assert.Equal(System.Net.HttpStatusCode.OK, getResponse.StatusCode);
        var retrieved = await getResponse.Content.ReadFromJsonAsync<EquipmentDto>(JsonOptions);
        Assert.Equal(created, retrieved);

        var afterCreate = await SnapshotFreshAsync(connectionString!);
        Assert.NotEqual(before, afterCreate);
        using var duplicateResponse = await client.PostAsJsonAsync("api/v1/equipment",
            new CreateEquipmentRequest("EQ-001", "Duplicate Camera", null, null), JsonOptions);
        Assert.Equal(System.Net.HttpStatusCode.Conflict, duplicateResponse.StatusCode);
        Assert.Equal(afterCreate, await SnapshotFreshAsync(connectionString!));
        await AssertPersistedEquipmentAsync(connectionString!, created.Id, equipmentCode, name);
    }

    [Fact]
    public async Task TC6_U16_Update_equipment_preserves_availability_and_borrowing_history()
    {
        var connectionString = Environment.GetEnvironmentVariable("LAB6_TEST_CONNECTION_STRING");
        Assert.False(string.IsNullOrWhiteSpace(connectionString), "Set LAB6_TEST_CONNECTION_STRING to the isolated Lab 6 PostgreSQL database.");
        await using var connection = new NpgsqlConnection(connectionString);
        await connection.OpenAsync();
        var database = await new NpgsqlCommand("SELECT current_database()", connection).ExecuteScalarAsync();
        Assert.Equal("equipment_borrowing_lab6_test", database);

        var baseUrl = Environment.GetEnvironmentVariable("LAB6_API_BASE_URL");
        Assert.False(string.IsNullOrWhiteSpace(baseUrl), "Set LAB6_API_BASE_URL to the running API that uses this same Lab 6 database.");
        using var client = new HttpClient { BaseAddress = new Uri(baseUrl!) };

        await ResetFixtureAsync(connection);
        var before = await SnapshotFreshAsync(connectionString!);

        using var updateResponse = await client.PutAsJsonAsync("api/v1/equipment/1",
            new UpdateEquipmentRequest("EQ-001", "Camera Updated", "TC6 descriptive edit", "Photography"), JsonOptions);
        Assert.Equal(System.Net.HttpStatusCode.OK, updateResponse.StatusCode);
        var updated = await updateResponse.Content.ReadFromJsonAsync<EquipmentDto>(JsonOptions);
        Assert.NotNull(updated);
        Assert.Equal(1, updated.Id);
        Assert.Equal("EQ-001", updated.EquipmentCode);
        Assert.Equal("Camera Updated", updated.Name);
        Assert.Equal("TC6 descriptive edit", updated.Description);
        Assert.Equal("Photography", updated.Type);
        Assert.False(updated.IsAvailable);

        using var getResponse = await client.GetAsync("api/v1/equipment/1");
        Assert.Equal(System.Net.HttpStatusCode.OK, getResponse.StatusCode);
        var retrieved = await getResponse.Content.ReadFromJsonAsync<EquipmentDto>(JsonOptions);
        Assert.Equal(updated, retrieved);

        using var historyResponse = await client.GetAsync("api/v1/equipment/1/borrowings");
        Assert.Equal(System.Net.HttpStatusCode.OK, historyResponse.StatusCode);
        var history = await historyResponse.Content.ReadFromJsonAsync<BorrowingDto[]>(JsonOptions);
        Assert.NotNull(history);
        Assert.Collection(history, borrowing =>
        {
            Assert.Equal(1, borrowing.Id);
            Assert.Equal(1, borrowing.StudentId);
            Assert.Equal(1, borrowing.EquipmentId);
            Assert.Equal("Ada Cruz", borrowing.StudentName);
            Assert.Equal("Camera Updated", borrowing.EquipmentName);
            Assert.Equal("Active", borrowing.Status);
        });

        await AssertEquipmentUpdatePersistedAsync(connectionString!);
        Assert.NotEqual(before, await SnapshotFreshAsync(connectionString!));
    }

    [Fact]
    public async Task TC6_E01_Normalized_identifiers_reject_api_and_direct_database_duplicates()
    {
        var connectionString = Environment.GetEnvironmentVariable("LAB6_TEST_CONNECTION_STRING");
        Assert.False(string.IsNullOrWhiteSpace(connectionString), "Set LAB6_TEST_CONNECTION_STRING to the isolated Lab 6 PostgreSQL database.");
        await using var connection = new NpgsqlConnection(connectionString);
        await connection.OpenAsync();
        var database = await new NpgsqlCommand("SELECT current_database()", connection).ExecuteScalarAsync();
        Assert.Equal("equipment_borrowing_lab6_test", database);

        var baseUrl = Environment.GetEnvironmentVariable("LAB6_API_BASE_URL");
        Assert.False(string.IsNullOrWhiteSpace(baseUrl), "Set LAB6_API_BASE_URL to the running API that uses this same Lab 6 database.");
        using var client = new HttpClient { BaseAddress = new Uri(baseUrl!) };

        await ResetFixtureAsync(connection);
        var before = await SnapshotFreshAsync(connectionString!);

        using var studentCreateResponse = await client.PostAsJsonAsync("api/v1/students",
            new CreateStudentRequest(" st-500 ", "TC6 Unique Student", null), JsonOptions);
        Assert.Equal(System.Net.HttpStatusCode.Created, studentCreateResponse.StatusCode);
        var student = await studentCreateResponse.Content.ReadFromJsonAsync<StudentDto>(JsonOptions);
        Assert.NotNull(student);
        Assert.Equal("st-500", student.StudentNumber);
        var afterStudentCreate = await SnapshotFreshAsync(connectionString!);

        using var duplicateStudentCreate = await client.PostAsJsonAsync("api/v1/students",
            new CreateStudentRequest("ST-500", "Duplicate Student", null), JsonOptions);
        Assert.Equal(System.Net.HttpStatusCode.Conflict, duplicateStudentCreate.StatusCode);
        using var duplicateStudentUpdate = await client.PutAsJsonAsync("api/v1/students/4",
            new UpdateStudentRequest(" st-100 ", "Should Not Replace S4", null), JsonOptions);
        Assert.Equal(System.Net.HttpStatusCode.Conflict, duplicateStudentUpdate.StatusCode);
        Assert.Equal(afterStudentCreate, await SnapshotFreshAsync(connectionString!));

        using var equipmentCreateResponse = await client.PostAsJsonAsync("api/v1/equipment",
            new CreateEquipmentRequest(" eq-008 ", "TC6 Unique Equipment", null, null), JsonOptions);
        Assert.Equal(System.Net.HttpStatusCode.Created, equipmentCreateResponse.StatusCode);
        var equipment = await equipmentCreateResponse.Content.ReadFromJsonAsync<EquipmentDto>(JsonOptions);
        Assert.NotNull(equipment);
        Assert.Equal("eq-008", equipment.EquipmentCode);
        Assert.True(equipment.IsAvailable);
        var afterEquipmentCreate = await SnapshotFreshAsync(connectionString!);

        using var duplicateEquipmentCreate = await client.PostAsJsonAsync("api/v1/equipment",
            new CreateEquipmentRequest("EQ-008", "Duplicate Equipment", null, null), JsonOptions);
        Assert.Equal(System.Net.HttpStatusCode.Conflict, duplicateEquipmentCreate.StatusCode);
        using var duplicateEquipmentUpdate = await client.PutAsJsonAsync("api/v1/equipment/7",
            new UpdateEquipmentRequest(" eq-001 ", "Should Not Replace E7", null, "Photography"), JsonOptions);
        Assert.Equal(System.Net.HttpStatusCode.Conflict, duplicateEquipmentUpdate.StatusCode);
        Assert.Equal(afterEquipmentCreate, await SnapshotFreshAsync(connectionString!));

        await AssertDirectUniqueViolationAsync(connection,
            "INSERT INTO \"Students\" (\"StudentNumber\", \"StudentNumberNormalized\", \"Name\", \"Contact\", \"IsAllowedToBorrow\") VALUES ('ST-DB-DUP','ST-100','Direct duplicate student',NULL,TRUE)");
        await AssertDirectUniqueViolationAsync(connection,
            "INSERT INTO \"Equipment\" (\"EquipmentNumber\", \"EquipmentNumberNormalized\", \"Name\", \"Type\", \"Description\", \"IsAvailable\") VALUES ('EQ-DB-DUP','EQ-001','Direct duplicate equipment','General',NULL,TRUE)");
        Assert.Equal(afterEquipmentCreate, await SnapshotFreshAsync(connectionString!));
        await AssertUniqueRecordCountsAsync(connectionString!);
        Assert.NotEqual(before, afterEquipmentCreate);
    }

    [Fact]
    public async Task TC6_E02_Borrowing_limits_allow_exact_boundary_and_reject_over_limit_atomically()
    {
        var connectionString = Environment.GetEnvironmentVariable("LAB6_TEST_CONNECTION_STRING");
        Assert.False(string.IsNullOrWhiteSpace(connectionString), "Set LAB6_TEST_CONNECTION_STRING to the isolated Lab 6 PostgreSQL database.");
        await using var connection = new NpgsqlConnection(connectionString);
        await connection.OpenAsync();
        var database = await new NpgsqlCommand("SELECT current_database()", connection).ExecuteScalarAsync();
        Assert.Equal("equipment_borrowing_lab6_test", database);

        var baseUrl = Environment.GetEnvironmentVariable("LAB6_API_BASE_URL");
        Assert.False(string.IsNullOrWhiteSpace(baseUrl), "Set LAB6_API_BASE_URL to the running API that uses this same Lab 6 database.");
        using var client = new HttpClient { BaseAddress = new Uri(baseUrl!) };
        var dueDate = Lab6TestDate.AddDays(2);

        // Subcase 1: S3 has two active items; one single issue reaches three.
        await ResetFixtureAsync(connection);
        using (var response = await client.PostAsJsonAsync("api/v1/borrowings", new CreateBorrowingRequest(3, 2, dueDate), JsonOptions))
        {
            Assert.Equal(System.Net.HttpStatusCode.Created, response.StatusCode);
            var borrowing = await response.Content.ReadFromJsonAsync<BorrowingDto>(JsonOptions);
            Assert.NotNull(borrowing);
            Assert.Equal(3, borrowing.StudentId);
            Assert.Equal(2, borrowing.EquipmentId);
            Assert.Equal("Active", borrowing.Status);
        }
        await AssertBorrowingLimitStateAsync(connectionString!, 3, 3, (2, false));

        // Subcase 2: S1 has one active item; two-item checkout reaches three.
        await ResetFixtureAsync(connection);
        using (var response = await client.PostAsJsonAsync("api/v1/checkout-requests", new CheckoutRequest(1, [2, 6], dueDate), JsonOptions))
        {
            Assert.Equal(System.Net.HttpStatusCode.Created, response.StatusCode);
            var checkout = await response.Content.ReadFromJsonAsync<CheckoutResponse>(JsonOptions);
            Assert.NotNull(checkout);
            Assert.Equal(2, checkout.Borrowings.Count);
            Assert.Equal(new[] { 2, 6 }, checkout.Borrowings.Select(b => b.EquipmentId).Order().ToArray());
            Assert.All(checkout.Borrowings, borrowing =>
            {
                Assert.Equal(1, borrowing.StudentId);
                Assert.Equal("Active", borrowing.Status);
            });
        }
        await AssertBorrowingLimitStateAsync(connectionString!, 1, 3, (2, false), (6, false));

        // Subcase 3: S3 has two active items; requesting two more must write nothing.
        await ResetFixtureAsync(connection);
        var beforeRejectedCheckout = await SnapshotFreshAsync(connectionString!);
        using (var response = await client.PostAsJsonAsync("api/v1/checkout-requests", new CheckoutRequest(3, [2, 6], dueDate), JsonOptions))
            Assert.Equal(System.Net.HttpStatusCode.Conflict, response.StatusCode);
        Assert.Equal(beforeRejectedCheckout, await SnapshotFreshAsync(connectionString!));
        await AssertBorrowingLimitStateAsync(connectionString!, 3, 2, (2, true), (6, true));
    }

    [Fact]
    public async Task TC6_E03_Protocol_and_business_errors_have_safe_responses_and_no_database_writes()
    {
        var connectionString = Environment.GetEnvironmentVariable("LAB6_TEST_CONNECTION_STRING");
        Assert.False(string.IsNullOrWhiteSpace(connectionString), "Set LAB6_TEST_CONNECTION_STRING to the isolated Lab 6 PostgreSQL database.");
        await using var connection = new NpgsqlConnection(connectionString);
        await connection.OpenAsync();
        var database = await new NpgsqlCommand("SELECT current_database()", connection).ExecuteScalarAsync();
        Assert.Equal("equipment_borrowing_lab6_test", database);

        var baseUrl = Environment.GetEnvironmentVariable("LAB6_API_BASE_URL");
        Assert.False(string.IsNullOrWhiteSpace(baseUrl), "Set LAB6_API_BASE_URL to the running API that uses this same Lab 6 database.");
        using var client = new HttpClient { BaseAddress = new Uri(baseUrl!) };

        await ResetFixtureAsync(connection);
        var before = await SnapshotFreshAsync(connectionString!);
        var dueDate = Lab6TestDate.AddDays(2);

        using (var malformedJson = new StringContent("{", Encoding.UTF8, "application/json"))
            await AssertErrorAsync(await client.PostAsync("api/v1/students", malformedJson), System.Net.HttpStatusCode.BadRequest, "invalid_request");

        await AssertErrorAsync(await client.PostAsJsonAsync("api/v1/students", new CreateStudentRequest("ST-500", " ", null), JsonOptions),
            System.Net.HttpStatusCode.BadRequest, "invalid_request");
        await AssertErrorAsync(await client.PostAsJsonAsync("api/v1/equipment", new CreateEquipmentRequest(" ", "Webcam", null, null), JsonOptions),
            System.Net.HttpStatusCode.BadRequest, "invalid_request");

        using (var invalidDate = new StringContent("""{"studentId":4,"equipmentId":2,"expectedReturnDate":"not-a-date"}""", Encoding.UTF8, "application/json"))
            await AssertErrorAsync(await client.PostAsync("api/v1/borrowings", invalidDate), System.Net.HttpStatusCode.BadRequest, "invalid_request");
        await AssertErrorAsync(await client.PostAsJsonAsync("api/v1/checkout-requests", new CheckoutRequest(4, [2, 2], dueDate), JsonOptions),
            System.Net.HttpStatusCode.BadRequest, "invalid_request");
        await AssertErrorAsync(await client.GetAsync("api/v1/borrowings?status=Overdue"), System.Net.HttpStatusCode.BadRequest, "invalid_request");

        await AssertErrorAsync(await client.GetAsync("api/v1/students/999999"), System.Net.HttpStatusCode.NotFound, "not_found");
        await AssertErrorAsync(await client.GetAsync("api/v1/no-such-route"), System.Net.HttpStatusCode.NotFound, "not_found");
        await AssertErrorAsync(await client.DeleteAsync("api/v1/students"), System.Net.HttpStatusCode.MethodNotAllowed, "method_not_allowed");
        await AssertErrorAsync(await client.PostAsJsonAsync("api/v1/borrowings", new CreateBorrowingRequest(2, 2, dueDate), JsonOptions),
            System.Net.HttpStatusCode.Conflict, "conflict");

        Assert.Equal(before, await SnapshotFreshAsync(connectionString!));
    }

    [Fact]
    public async Task TC6_E04_Postgres_failure_after_insert_returns_safe_500_and_rolls_back_checkout()
    {
        var connectionString = Environment.GetEnvironmentVariable("LAB6_TEST_CONNECTION_STRING");
        Assert.False(string.IsNullOrWhiteSpace(connectionString), "Set LAB6_TEST_CONNECTION_STRING to the isolated Lab 6 PostgreSQL database.");
        await using var connection = new NpgsqlConnection(connectionString);
        await connection.OpenAsync();
        var database = await new NpgsqlCommand("SELECT current_database()", connection).ExecuteScalarAsync();
        Assert.Equal("equipment_borrowing_lab6_test", database);

        var baseUrl = Environment.GetEnvironmentVariable("LAB6_API_BASE_URL");
        Assert.False(string.IsNullOrWhiteSpace(baseUrl), "Set LAB6_API_BASE_URL to the running API that uses this same Lab 6 database.");
        using var client = new HttpClient { BaseAddress = new Uri(baseUrl!) };

        await ResetFixtureAsync(connection);
        var before = await SnapshotFreshAsync(connectionString!);
        var sequenceBefore = await BorrowingSequenceLastValueAsync(connectionString!);

        try
        {
            await InstallAfterWriteFailureAsync(connection);
            using var response = await client.PostAsJsonAsync("api/v1/checkout-requests",
                new CheckoutRequest(4, [2, 6], Lab6TestDate.AddDays(2)), JsonOptions);
            await AssertErrorAsync(response, System.Net.HttpStatusCode.InternalServerError, "server_error");

            var sequenceAfter = await BorrowingSequenceLastValueAsync(connectionString!);
            Assert.True(sequenceAfter > sequenceBefore, "The AFTER INSERT fault must fire only after PostgreSQL allocates an identity for the inserted row.");
            Assert.Equal(before, await SnapshotFreshAsync(connectionString!));
            await AssertBorrowingLimitStateAsync(connectionString!, 4, 0, (2, true), (6, true));
        }
        finally
        {
            await RemoveAfterWriteFailureAsync(connection);
        }
    }

    [Fact]
    public async Task TC6_E05_Stale_checkout_conflicts_and_database_blocks_second_active_equipment_row()
    {
        var connectionString = Environment.GetEnvironmentVariable("LAB6_TEST_CONNECTION_STRING");
        Assert.False(string.IsNullOrWhiteSpace(connectionString), "Set LAB6_TEST_CONNECTION_STRING to the isolated Lab 6 PostgreSQL database.");
        await using var connection = new NpgsqlConnection(connectionString);
        await connection.OpenAsync();
        var database = await new NpgsqlCommand("SELECT current_database()", connection).ExecuteScalarAsync();
        Assert.Equal("equipment_borrowing_lab6_test", database);

        var baseUrl = Environment.GetEnvironmentVariable("LAB6_API_BASE_URL");
        Assert.False(string.IsNullOrWhiteSpace(baseUrl), "Set LAB6_API_BASE_URL to the running API that uses this same Lab 6 database.");
        using var client = new HttpClient { BaseAddress = new Uri(baseUrl!) };

        await ResetFixtureAsync(connection);
        var dueDate = Lab6TestDate.AddDays(2);
        var before = await SnapshotFreshAsync(connectionString!);

        using var observedResponse = await client.GetAsync("api/v1/equipment/2");
        Assert.Equal(System.Net.HttpStatusCode.OK, observedResponse.StatusCode);
        var observed = await observedResponse.Content.ReadFromJsonAsync<EquipmentDto>(JsonOptions);
        Assert.NotNull(observed);
        Assert.True(observed.IsAvailable);

        // Another HTTP operation changes E2 after the stale availability observation.
        using var firstBorrowResponse = await client.PostAsJsonAsync("api/v1/borrowings",
            new CreateBorrowingRequest(4, 2, dueDate), JsonOptions);
        Assert.Equal(System.Net.HttpStatusCode.Created, firstBorrowResponse.StatusCode);
        var firstBorrow = await firstBorrowResponse.Content.ReadFromJsonAsync<BorrowingDto>(JsonOptions);
        Assert.NotNull(firstBorrow);
        Assert.Equal(4, firstBorrow.StudentId);
        Assert.Equal(2, firstBorrow.EquipmentId);
        Assert.Equal("Active", firstBorrow.Status);
        var afterFirstBorrow = await SnapshotFreshAsync(connectionString!);

        using var staleCheckoutResponse = await client.PostAsJsonAsync("api/v1/checkout-requests",
            new CheckoutRequest(1, [2, 6], dueDate), JsonOptions);
        await AssertErrorAsync(staleCheckoutResponse, System.Net.HttpStatusCode.Conflict, "conflict");
        Assert.Equal(afterFirstBorrow, await SnapshotFreshAsync(connectionString!));
        await AssertSingleActiveEquipmentStateAsync(connectionString!, 2, 1, 6, true);

        await using (var duplicateActiveInsert = new NpgsqlCommand(
            "INSERT INTO \"Borrowings\" (\"StudentId\", \"EquipmentId\", \"BorrowedOn\", \"ExpectedReturnOn\", \"Status\", \"ReturnedOn\") VALUES (1,2,@testDate,@testDate+2,'Active',NULL)", connection))
        {
            duplicateActiveInsert.Parameters.AddWithValue("testDate", Lab6TestDate);
            await AssertDirectUniqueViolationAsync(connection, duplicateActiveInsert);
        }
        Assert.Equal(afterFirstBorrow, await SnapshotFreshAsync(connectionString!));
        await AssertSingleActiveEquipmentStateAsync(connectionString!, 2, 1, 6, true);
        Assert.NotEqual(before, afterFirstBorrow);
    }

    [Fact]
    public async Task TC6_E06_Optional_fields_clear_and_invalid_protected_edits_leave_rows_unchanged()
    {
        var connectionString = Environment.GetEnvironmentVariable("LAB6_TEST_CONNECTION_STRING");
        Assert.False(string.IsNullOrWhiteSpace(connectionString), "Set LAB6_TEST_CONNECTION_STRING to the isolated Lab 6 PostgreSQL database.");
        await using var connection = new NpgsqlConnection(connectionString);
        await connection.OpenAsync();
        var database = await new NpgsqlCommand("SELECT current_database()", connection).ExecuteScalarAsync();
        Assert.Equal("equipment_borrowing_lab6_test", database);

        var baseUrl = Environment.GetEnvironmentVariable("LAB6_API_BASE_URL");
        Assert.False(string.IsNullOrWhiteSpace(baseUrl), "Set LAB6_API_BASE_URL to the running API that uses this same Lab 6 database.");
        using var client = new HttpClient { BaseAddress = new Uri(baseUrl!) };

        await ResetFixtureAsync(connection);
        await using (var seedOptionalFields = new NpgsqlCommand("UPDATE \"Students\" SET \"Contact\"='TC6 seeded contact' WHERE \"Id\"=1; UPDATE \"Equipment\" SET \"Description\"='TC6 seeded description' WHERE \"Id\"=1", connection))
            await seedOptionalFields.ExecuteNonQueryAsync();
        var before = await SnapshotFreshAsync(connectionString!);

        using var clearStudentResponse = await client.PutAsJsonAsync("api/v1/students/1",
            new UpdateStudentRequest("ST-100", "Ada Cruz", null), JsonOptions);
        Assert.Equal(System.Net.HttpStatusCode.OK, clearStudentResponse.StatusCode);
        var clearedStudent = await clearStudentResponse.Content.ReadFromJsonAsync<StudentDto>(JsonOptions);
        Assert.NotNull(clearedStudent);
        Assert.Equal(1, clearedStudent.Id);
        Assert.Null(clearedStudent.Contact);

        using var clearEquipmentResponse = await client.PutAsJsonAsync("api/v1/equipment/1",
            new UpdateEquipmentRequest("EQ-001", "Camera", null, "Photography"), JsonOptions);
        Assert.Equal(System.Net.HttpStatusCode.OK, clearEquipmentResponse.StatusCode);
        var clearedEquipment = await clearEquipmentResponse.Content.ReadFromJsonAsync<EquipmentDto>(JsonOptions);
        Assert.NotNull(clearedEquipment);
        Assert.Equal(1, clearedEquipment.Id);
        Assert.Null(clearedEquipment.Description);
        Assert.False(clearedEquipment.IsAvailable);
        var afterClear = await SnapshotFreshAsync(connectionString!);
        Assert.NotEqual(before, afterClear);

        await AssertErrorAsync(await client.PutAsJsonAsync("api/v1/students/1",
            new UpdateStudentRequest("ST-100", " ", "must not persist"), JsonOptions), System.Net.HttpStatusCode.BadRequest, "invalid_request");
        await AssertErrorAsync(await client.PutAsJsonAsync("api/v1/students/4",
            new UpdateStudentRequest(" st-100 ", "Duplicate Identifier", null), JsonOptions), System.Net.HttpStatusCode.Conflict, "duplicate_identifier");
        await AssertErrorAsync(await client.PutAsJsonAsync("api/v1/equipment/1",
            new UpdateEquipmentRequest("EQ-001", " ", "must not persist", "Photography"), JsonOptions), System.Net.HttpStatusCode.BadRequest, "invalid_request");
        await AssertErrorAsync(await client.PutAsJsonAsync("api/v1/equipment/7",
            new UpdateEquipmentRequest(" eq-001 ", "Duplicate Item", null, "Photography"), JsonOptions), System.Net.HttpStatusCode.Conflict, "duplicate_identifier");
        using (var protectedAvailability = new StringContent("""{"equipmentCode":"EQ-001","name":"Camera","description":null,"isAvailable":true}""", Encoding.UTF8, "application/json"))
            await AssertErrorAsync(await client.PutAsync("api/v1/equipment/1", protectedAvailability), System.Net.HttpStatusCode.BadRequest, "invalid_request");
        Assert.Equal(afterClear, await SnapshotFreshAsync(connectionString!));

        using var studentHistoryResponse = await client.GetAsync("api/v1/students/1/borrowings");
        Assert.Equal(System.Net.HttpStatusCode.OK, studentHistoryResponse.StatusCode);
        var studentHistory = await studentHistoryResponse.Content.ReadFromJsonAsync<BorrowingDto[]>(JsonOptions);
        Assert.NotNull(studentHistory);
        Assert.Equal(new[] { 2, 1 }, studentHistory.Select(b => b.Id).ToArray());
        using var equipmentHistoryResponse = await client.GetAsync("api/v1/equipment/1/borrowings");
        Assert.Equal(System.Net.HttpStatusCode.OK, equipmentHistoryResponse.StatusCode);
        var equipmentHistory = await equipmentHistoryResponse.Content.ReadFromJsonAsync<BorrowingDto[]>(JsonOptions);
        Assert.NotNull(equipmentHistory);
        Assert.Collection(equipmentHistory, borrowing =>
        {
            Assert.Equal(1, borrowing.Id);
            Assert.Equal(1, borrowing.StudentId);
            Assert.Equal(1, borrowing.EquipmentId);
            Assert.Equal("Active", borrowing.Status);
        });
        await AssertOptionalFieldStatePersistedAsync(connectionString!);
    }

    [Fact]
    public async Task TC6_E07_Transport_server_error_and_lost_acknowledgement_are_distinct_and_not_retried()
    {
        var connectionString = Environment.GetEnvironmentVariable("LAB6_TEST_CONNECTION_STRING");
        Assert.False(string.IsNullOrWhiteSpace(connectionString), "Set LAB6_TEST_CONNECTION_STRING to the isolated Lab 6 PostgreSQL database.");
        await using var connection = new NpgsqlConnection(connectionString);
        await connection.OpenAsync();
        var database = await new NpgsqlCommand("SELECT current_database()", connection).ExecuteScalarAsync();
        Assert.Equal("equipment_borrowing_lab6_test", database);

        var baseUrl = Environment.GetEnvironmentVariable("LAB6_API_BASE_URL");
        Assert.False(string.IsNullOrWhiteSpace(baseUrl), "Set LAB6_API_BASE_URL to the running API that uses this same Lab 6 database.");
        var dueDate = Lab6TestDate.AddDays(2);

        // E07a: simulate connection failure before an HTTP response exists.
        await ResetFixtureAsync(connection);
        var transportBefore = await SnapshotFreshAsync(connectionString!);
        var unavailableHandler = new FailingTransportHandler(HttpRequestError.ConnectionError);
        using (var unavailableHttp = new HttpClient(unavailableHandler) { BaseAddress = new Uri("http://unreachable.test/") })
        {
            var apiClient = new EquipmentBorrowingApiClient(unavailableHttp);
            var exception = await Assert.ThrowsAsync<EquipmentBorrowingApiException>(
                () => apiClient.BorrowAsync(new CreateBorrowingRequest(4, 2, dueDate)));
            Assert.Null(exception.StatusCode);
            Assert.Equal("api_unreachable", exception.Code);
            Assert.Contains("nothing was saved", exception.Message, StringComparison.OrdinalIgnoreCase);
            Assert.Equal(1, unavailableHandler.RequestCount);
        }
        Assert.Equal(transportBefore, await SnapshotFreshAsync(connectionString!));

        // E07b: reachable API returns a safe HTTP 500 after PostgreSQL INSERT.
        await ResetFixtureAsync(connection);
        var serverFailureBefore = await SnapshotFreshAsync(connectionString!);
        var sequenceBefore = await BorrowingSequenceLastValueAsync(connectionString!);
        try
        {
            await InstallAfterWriteFailureAsync(connection);
            using var serverHttp = new HttpClient { BaseAddress = new Uri(baseUrl!) };
            var apiClient = new EquipmentBorrowingApiClient(serverHttp);
            var exception = await Assert.ThrowsAsync<EquipmentBorrowingApiException>(
                () => apiClient.BorrowAsync(new CreateBorrowingRequest(4, 2, dueDate)));
            Assert.Equal(System.Net.HttpStatusCode.InternalServerError, exception.StatusCode);
            Assert.Equal("server_error", exception.Code);
            Assert.True(exception.IsServerError);
            Assert.Contains("API is reachable", EquipmentBorrowingApiFeedback.For(exception), StringComparison.OrdinalIgnoreCase);
            Assert.True(EquipmentBorrowingApiFeedback.NeedsRefresh(exception));
            Assert.DoesNotContain("TC6 controlled", exception.Message, StringComparison.OrdinalIgnoreCase);
            Assert.True(await BorrowingSequenceLastValueAsync(connectionString!) > sequenceBefore);
            Assert.Equal(serverFailureBefore, await SnapshotFreshAsync(connectionString!));
            await AssertBorrowingLimitStateAsync(connectionString!, 4, 0, (2, true));
        }
        finally
        {
            await RemoveAfterWriteFailureAsync(connection);
        }

        // E07c: the real API commits, but a test handler drops the response to simulate a lost acknowledgement.
        await ResetFixtureAsync(connection);
        using var upstream = new HttpClient();
        var lostAcknowledgementHandler = new CommitThenLoseAcknowledgementHandler(upstream, new Uri(baseUrl!));
        using var simulatedHttp = new HttpClient(lostAcknowledgementHandler) { BaseAddress = new Uri("http://client.test/") };
        var uncertainClient = new EquipmentBorrowingApiClient(simulatedHttp);
        var outcome = await Assert.ThrowsAsync<EquipmentBorrowingApiException>(
            () => uncertainClient.CheckoutAsync(new CheckoutRequest(4, [2, 6], dueDate)));
        Assert.Null(outcome.StatusCode);
        Assert.Equal("outcome_unknown", outcome.Code);
        Assert.Contains("No response was received", outcome.Message, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("Refresh the affected records before deciding whether to retry", EquipmentBorrowingApiFeedback.For(outcome), StringComparison.OrdinalIgnoreCase);
        Assert.True(EquipmentBorrowingApiFeedback.NeedsRefresh(outcome));
        Assert.Equal(1, lostAcknowledgementHandler.RequestCount);
        await AssertUnknownOutcomeCheckoutPersistedAsync(connectionString!);
    }

    [Fact]
    public async Task TC6_E08_Creates_borrowing_and_return_persist_across_fresh_connections()
    {
        var connectionString = Environment.GetEnvironmentVariable("LAB6_TEST_CONNECTION_STRING");
        Assert.False(string.IsNullOrWhiteSpace(connectionString), "Set LAB6_TEST_CONNECTION_STRING to the isolated Lab 6 PostgreSQL database.");
        await using var connection = new NpgsqlConnection(connectionString);
        await connection.OpenAsync();
        var database = await new NpgsqlCommand("SELECT current_database()", connection).ExecuteScalarAsync();
        Assert.Equal("equipment_borrowing_lab6_test", database);

        var baseUrl = Environment.GetEnvironmentVariable("LAB6_API_BASE_URL");
        Assert.False(string.IsNullOrWhiteSpace(baseUrl), "Set LAB6_API_BASE_URL to the running API that uses this same Lab 6 database.");
        using var client = new HttpClient { BaseAddress = new Uri(baseUrl!) };

        await ResetFixtureAsync(connection);
        var today = Lab6TestDate;
        var dueDate = today.AddDays(2);

        using var studentResponse = await client.PostAsJsonAsync("api/v1/students",
            new CreateStudentRequest("ST-500", "TC6 Restart Student", null), JsonOptions);
        Assert.Equal(System.Net.HttpStatusCode.Created, studentResponse.StatusCode);
        Assert.NotNull(studentResponse.Headers.Location);
        var student = await studentResponse.Content.ReadFromJsonAsync<StudentDto>(JsonOptions);
        Assert.NotNull(student);
        Assert.Equal(5, student.Id);
        Assert.True(student.IsEligible);
        using var studentGetResponse = await client.GetAsync(studentResponse.Headers.Location);
        Assert.Equal(System.Net.HttpStatusCode.OK, studentGetResponse.StatusCode);
        Assert.Equal(student, await studentGetResponse.Content.ReadFromJsonAsync<StudentDto>(JsonOptions));

        using var equipmentResponse = await client.PostAsJsonAsync("api/v1/equipment",
            new CreateEquipmentRequest("EQ-008", "TC6 Restart Camera", "Restart persistence check", "Photography"), JsonOptions);
        Assert.Equal(System.Net.HttpStatusCode.Created, equipmentResponse.StatusCode);
        Assert.NotNull(equipmentResponse.Headers.Location);
        var equipment = await equipmentResponse.Content.ReadFromJsonAsync<EquipmentDto>(JsonOptions);
        Assert.NotNull(equipment);
        Assert.Equal(8, equipment.Id);
        Assert.True(equipment.IsAvailable);
        using var equipmentGetResponse = await client.GetAsync(equipmentResponse.Headers.Location);
        Assert.Equal(System.Net.HttpStatusCode.OK, equipmentGetResponse.StatusCode);
        Assert.Equal(equipment, await equipmentGetResponse.Content.ReadFromJsonAsync<EquipmentDto>(JsonOptions));

        using var borrowResponse = await client.PostAsJsonAsync("api/v1/borrowings",
            new CreateBorrowingRequest(student.Id, equipment.Id, dueDate), JsonOptions);
        Assert.Equal(System.Net.HttpStatusCode.Created, borrowResponse.StatusCode);
        Assert.NotNull(borrowResponse.Headers.Location);
        var borrowing = await borrowResponse.Content.ReadFromJsonAsync<BorrowingDto>(JsonOptions);
        Assert.NotNull(borrowing);
        Assert.Equal(5, borrowing.Id);
        Assert.Equal(student.Id, borrowing.StudentId);
        Assert.Equal(equipment.Id, borrowing.EquipmentId);
        Assert.Equal(today, borrowing.BorrowedDate);
        Assert.Equal(dueDate, borrowing.ExpectedReturnDate);
        Assert.Equal("Active", borrowing.Status);
        await AssertE08PersistedStateAsync(connectionString!, student.Id, equipment.Id, borrowing.Id, today, dueDate, returned: false);

        using var returnResponse = await client.PostAsJsonAsync($"api/v1/borrowings/{borrowing.Id}/return", new ReturnRequest(), JsonOptions);
        Assert.Equal(System.Net.HttpStatusCode.OK, returnResponse.StatusCode);
        var returned = await returnResponse.Content.ReadFromJsonAsync<BorrowingDto>(JsonOptions);
        Assert.NotNull(returned);
        Assert.Equal(borrowing.Id, returned.Id);
        Assert.Equal(student.Id, returned.StudentId);
        Assert.Equal(equipment.Id, returned.EquipmentId);
        Assert.Equal(today, returned.ReturnedDate);
        Assert.Equal("Returned", returned.Status);

        using var detailResponse = await client.GetAsync($"api/v1/borrowings/{borrowing.Id}");
        Assert.Equal(System.Net.HttpStatusCode.OK, detailResponse.StatusCode);
        Assert.Equal(returned, await detailResponse.Content.ReadFromJsonAsync<BorrowingDto>(JsonOptions));
        using var studentHistoryResponse = await client.GetAsync($"api/v1/students/{student.Id}/borrowings");
        Assert.Equal(System.Net.HttpStatusCode.OK, studentHistoryResponse.StatusCode);
        var studentHistory = await studentHistoryResponse.Content.ReadFromJsonAsync<BorrowingDto[]>(JsonOptions);
        Assert.NotNull(studentHistory);
        Assert.Collection(studentHistory, history => Assert.Equal(returned, history));
        using var equipmentHistoryResponse = await client.GetAsync($"api/v1/equipment/{equipment.Id}/borrowings");
        Assert.Equal(System.Net.HttpStatusCode.OK, equipmentHistoryResponse.StatusCode);
        var equipmentHistory = await equipmentHistoryResponse.Content.ReadFromJsonAsync<BorrowingDto[]>(JsonOptions);
        Assert.NotNull(equipmentHistory);
        Assert.Collection(equipmentHistory, history => Assert.Equal(returned, history));
        await AssertE08PersistedStateAsync(connectionString!, student.Id, equipment.Id, borrowing.Id, today, dueDate, returned: true);
    }

    private static void AssertItem(EquipmentDto item, int id, string code, string name, bool available)
    {
        Assert.Equal(id, item.Id);
        Assert.Equal(code, item.EquipmentCode);
        Assert.Equal(name, item.Name);
        Assert.Equal(available, item.IsAvailable);
    }

    private static void AssertBorrowing(BorrowingDto borrowing, int id, int studentId, int equipmentId, string studentName, string equipmentName)
    {
        Assert.Equal(id, borrowing.Id);
        Assert.Equal(studentId, borrowing.StudentId);
        Assert.Equal(equipmentId, borrowing.EquipmentId);
        Assert.Equal(studentName, borrowing.StudentName);
        Assert.Equal(equipmentName, borrowing.EquipmentName);
        Assert.Equal("Active", borrowing.Status);
        Assert.Null(borrowing.ReturnedDate);
    }

    private static async Task AssertBorrowingIdsAsync(HttpClient client, string path, int[] expectedIds)
    {
        using var response = await client.GetAsync(path);
        Assert.Equal(System.Net.HttpStatusCode.OK, response.StatusCode);
        var borrowings = await response.Content.ReadFromJsonAsync<BorrowingDto[]>(JsonOptions);
        Assert.NotNull(borrowings);
        Assert.Equal(expectedIds, borrowings.Select(borrowing => borrowing.Id).ToArray());
    }

    private static async Task AssertErrorAsync(HttpResponseMessage response, System.Net.HttpStatusCode expectedStatus, string expectedCode)
    {
        using (response)
        {
            Assert.Equal(expectedStatus, response.StatusCode);
            var raw = await response.Content.ReadAsStringAsync();
            var error = JsonSerializer.Deserialize<ErrorDto>(raw, JsonOptions);
            Assert.NotNull(error);
            Assert.Equal(expectedCode, error.Code);
            Assert.False(string.IsNullOrWhiteSpace(error.Message));
            Assert.DoesNotContain("password", raw, StringComparison.OrdinalIgnoreCase);
            Assert.DoesNotContain("stacktrace", raw, StringComparison.OrdinalIgnoreCase);
            Assert.DoesNotContain("exception", raw, StringComparison.OrdinalIgnoreCase);
        }
    }

    private static async Task ResetFixtureAsync(NpgsqlConnection connection)
    {
        const string catalogSql = """
            TRUNCATE TABLE "Borrowings", "Equipment", "Students" RESTART IDENTITY CASCADE;
            INSERT INTO "Students" ("StudentNumber", "StudentNumberNormalized", "Name", "Contact", "IsAllowedToBorrow") VALUES
              ('ST-100','ST-100','Ada Cruz',NULL,TRUE),
              ('ST-200','ST-200','Ben Diaz',NULL,FALSE),
              ('ST-300','ST-300','Cara Lim',NULL,TRUE),
              ('ST-400','ST-400','Dani Ong',NULL,TRUE);
            INSERT INTO "Equipment" ("EquipmentNumber", "EquipmentNumberNormalized", "Name", "Type", "Description", "IsAvailable") VALUES
              ('EQ-001','EQ-001','Camera','Photography',NULL,FALSE),
              ('EQ-002','EQ-002','Laptop','Computer',NULL,TRUE),
              ('EQ-003','EQ-003','Projector','Audio Visual',NULL,TRUE),
              ('EQ-004','EQ-004','Tablet','Computer',NULL,FALSE),
              ('EQ-005','EQ-005','Microphone','Audio Visual',NULL,FALSE),
              ('EQ-006','EQ-006','Tripod','Photography',NULL,TRUE),
              ('EQ-007','EQ-007','Speaker','Audio Visual',NULL,TRUE);
            """;
        await using (var catalogCommand = new NpgsqlCommand(catalogSql, connection))
            await catalogCommand.ExecuteNonQueryAsync();

        const string borrowingSql = """
            INSERT INTO "Borrowings" ("StudentId", "EquipmentId", "BorrowedOn", "ExpectedReturnOn", "Status", "ReturnedOn") VALUES
              (1,1,@testDate-9,@testDate-1,'Active',NULL),
              (1,3,@testDate-8,@testDate+2,'Returned',@testDate-2),
              (3,4,@testDate-7,@testDate+2,'Active',NULL),
              (3,5,@testDate-7,@testDate+2,'Active',NULL);
            """;
        await using var command = new NpgsqlCommand(borrowingSql, connection);
        command.Parameters.AddWithValue("testDate", Lab6TestDate);
        await command.ExecuteNonQueryAsync();
    }

    private static async Task EmptyFixtureAsync(NpgsqlConnection connection)
    {
        await using var command = new NpgsqlCommand("TRUNCATE TABLE \"Borrowings\", \"Equipment\", \"Students\" RESTART IDENTITY CASCADE", connection);
        await command.ExecuteNonQueryAsync();
    }

    private static DateOnly Lab6TestDate
    {
        get
        {
            var value = Environment.GetEnvironmentVariable("LAB6_TEST_DATE");
            if (!DateOnly.TryParseExact(value, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out var date))
                throw new InvalidOperationException("Set LAB6_TEST_DATE to the fixed yyyy-MM-dd test date used by the API and PostgreSQL fixture.");
            return date;
        }
    }

    private static async Task<string> SnapshotAsync(NpgsqlConnection connection)
    {
        const string sql = """
            SELECT concat(
              (SELECT string_agg(concat_ws('|', "Id", "EquipmentNumber", "EquipmentNumberNormalized", "Name", "Type", COALESCE("Description", '<null>'), "IsAvailable"), chr(10) ORDER BY "Id") FROM "Equipment"),
              chr(10), '--borrowings--', chr(10),
              (SELECT string_agg(concat_ws('|', "Id", "StudentId", "EquipmentId", "BorrowedOn", "ExpectedReturnOn", "Status", COALESCE("ReturnedOn"::text, '<null>')), chr(10) ORDER BY "Id") FROM "Borrowings"),
              chr(10), '--students--', chr(10),
              (SELECT string_agg(concat_ws('|', "Id", "StudentNumber", "StudentNumberNormalized", "Name", COALESCE("Contact", '<null>'), "IsAllowedToBorrow"), chr(10) ORDER BY "Id") FROM "Students"))
            """;
        await using var command = new NpgsqlCommand(sql, connection);
        return (string?)await command.ExecuteScalarAsync() ?? string.Empty;
    }

    private static async Task<string> SnapshotFreshAsync(string connectionString)
    {
        await using var connection = new NpgsqlConnection(connectionString);
        await connection.OpenAsync();
        return await SnapshotAsync(connection);
    }

    private static async Task AssertPersistedBorrowingAsync(string connectionString, int borrowingId, DateOnly borrowedDate, DateOnly expectedReturnDate)
    {
        const string sql = """
            SELECT b."StudentId", b."EquipmentId", b."BorrowedOn", b."ExpectedReturnOn", b."Status", e."IsAvailable"
            FROM "Borrowings" b
            JOIN "Equipment" e ON e."Id" = b."EquipmentId"
            WHERE b."Id" = @id
            """;
        await using var connection = new NpgsqlConnection(connectionString);
        await connection.OpenAsync();
        await using var command = new NpgsqlCommand(sql, connection);
        command.Parameters.AddWithValue("id", borrowingId);
        await using var reader = await command.ExecuteReaderAsync();
        Assert.True(await reader.ReadAsync(), "The borrowing must exist on a fresh PostgreSQL connection.");
        Assert.Equal(4, reader.GetInt32(0));
        Assert.Equal(2, reader.GetInt32(1));
        Assert.Equal(borrowedDate, reader.GetFieldValue<DateOnly>(2));
        Assert.Equal(expectedReturnDate, reader.GetFieldValue<DateOnly>(3));
        Assert.Equal("Active", reader.GetString(4));
        Assert.False(reader.GetBoolean(5));
        Assert.False(await reader.ReadAsync(), "The generated borrowing ID must identify exactly one row.");
    }

    private static async Task AssertPersistedReturnAsync(string connectionString, DateOnly returnedDate)
    {
        const string sql = """
            SELECT b."StudentId", b."EquipmentId", b."Status", b."ReturnedOn", e."IsAvailable"
            FROM "Borrowings" b
            JOIN "Equipment" e ON e."Id" = b."EquipmentId"
            WHERE b."Id" = 1
            """;
        await using var connection = new NpgsqlConnection(connectionString);
        await connection.OpenAsync();
        await using var command = new NpgsqlCommand(sql, connection);
        await using var reader = await command.ExecuteReaderAsync();
        Assert.True(await reader.ReadAsync(), "The original borrowing must remain in PostgreSQL history.");
        Assert.Equal(1, reader.GetInt32(0));
        Assert.Equal(1, reader.GetInt32(1));
        Assert.Equal("Returned", reader.GetString(2));
        Assert.Equal(returnedDate, reader.GetFieldValue<DateOnly>(3));
        Assert.True(reader.GetBoolean(4));
        Assert.False(await reader.ReadAsync());
    }

    private static async Task AssertPersistedStudentAsync(string connectionString, int expectedId, string studentNumber, string fullName)
    {
        const string sql = """
            SELECT "Id", "StudentNumber", "StudentNumberNormalized", "Name", "Contact", "IsAllowedToBorrow"
            FROM "Students"
            WHERE "StudentNumberNormalized" = @number
            """;
        await using var connection = new NpgsqlConnection(connectionString);
        await connection.OpenAsync();
        await using var command = new NpgsqlCommand(sql, connection);
        command.Parameters.AddWithValue("number", studentNumber);
        await using var reader = await command.ExecuteReaderAsync();
        Assert.True(await reader.ReadAsync(), "The registered student must exist on a fresh PostgreSQL connection.");
        Assert.Equal(expectedId, reader.GetInt32(0));
        Assert.Equal(studentNumber, reader.GetString(1));
        Assert.Equal(studentNumber, reader.GetString(2));
        Assert.Equal(fullName, reader.GetString(3));
        Assert.True(reader.IsDBNull(4));
        Assert.True(reader.GetBoolean(5));
        Assert.False(await reader.ReadAsync(), "The new student number must identify exactly one row.");
    }

    private static async Task AssertPersistedEquipmentAsync(string connectionString, int expectedId, string equipmentCode, string name)
    {
        const string sql = """
            SELECT "Id", "EquipmentNumber", "EquipmentNumberNormalized", "Name", "Description", "IsAvailable"
            FROM "Equipment"
            WHERE "EquipmentNumberNormalized" = @code
            """;
        await using var connection = new NpgsqlConnection(connectionString);
        await connection.OpenAsync();
        await using var command = new NpgsqlCommand(sql, connection);
        command.Parameters.AddWithValue("code", equipmentCode);
        await using var reader = await command.ExecuteReaderAsync();
        Assert.True(await reader.ReadAsync(), "The registered equipment must exist on a fresh PostgreSQL connection.");
        Assert.Equal(expectedId, reader.GetInt32(0));
        Assert.Equal(equipmentCode, reader.GetString(1));
        Assert.Equal(equipmentCode, reader.GetString(2));
        Assert.Equal(name, reader.GetString(3));
        Assert.True(reader.IsDBNull(4));
        Assert.True(reader.GetBoolean(5));
        Assert.False(await reader.ReadAsync(), "The new equipment code must identify exactly one row.");
    }

    private static async Task AssertEquipmentUpdatePersistedAsync(string connectionString)
    {
        const string sql = """
            SELECT e."Id", e."EquipmentNumber", e."EquipmentNumberNormalized", e."Name", e."Type", e."Description", e."IsAvailable",
                   b."Id", b."StudentId", b."EquipmentId", b."Status"
            FROM "Equipment" e
            LEFT JOIN "Borrowings" b ON b."EquipmentId" = e."Id"
            WHERE e."Id" = 1
            ORDER BY b."Id"
            """;
        await using var connection = new NpgsqlConnection(connectionString);
        await connection.OpenAsync();
        await using var command = new NpgsqlCommand(sql, connection);
        await using var reader = await command.ExecuteReaderAsync();
        Assert.True(await reader.ReadAsync(), "The edited equipment must exist on a fresh PostgreSQL connection.");
        Assert.Equal(1, reader.GetInt32(0));
        Assert.Equal("EQ-001", reader.GetString(1));
        Assert.Equal("EQ-001", reader.GetString(2));
        Assert.Equal("Camera Updated", reader.GetString(3));
        Assert.Equal("Photography", reader.GetString(4));
        Assert.Equal("TC6 descriptive edit", reader.GetString(5));
        Assert.False(reader.GetBoolean(6));
        Assert.Equal(1, reader.GetInt32(7));
        Assert.Equal(1, reader.GetInt32(8));
        Assert.Equal(1, reader.GetInt32(9));
        Assert.Equal("Active", reader.GetString(10));
        Assert.False(await reader.ReadAsync(), "The original borrowing relationship must remain unchanged.");
    }

    private static async Task AssertDirectUniqueViolationAsync(NpgsqlConnection connection, NpgsqlCommand command)
    {
        await using var transaction = await connection.BeginTransactionAsync();
        command.Connection = connection;
        command.Transaction = transaction;
        var exception = await Assert.ThrowsAsync<PostgresException>(() => command.ExecuteNonQueryAsync());
        Assert.Equal(PostgresErrorCodes.UniqueViolation, exception.SqlState);
        await transaction.RollbackAsync();
    }

    private static async Task AssertDirectUniqueViolationAsync(NpgsqlConnection connection, string sql)
    {
        await using var transaction = await connection.BeginTransactionAsync();
        await using var command = new NpgsqlCommand(sql, connection, transaction);
        var exception = await Assert.ThrowsAsync<PostgresException>(() => command.ExecuteNonQueryAsync());
        Assert.Equal(PostgresErrorCodes.UniqueViolation, exception.SqlState);
        await transaction.RollbackAsync();
    }

    private static async Task AssertUniqueRecordCountsAsync(string connectionString)
    {
        const string sql = """
            SELECT
              (SELECT count(*) FROM "Students" WHERE "StudentNumberNormalized" = 'ST-500'),
              (SELECT count(*) FROM "Students" WHERE "StudentNumberNormalized" = 'ST-100'),
              (SELECT count(*) FROM "Equipment" WHERE "EquipmentNumberNormalized" = 'EQ-008'),
              (SELECT count(*) FROM "Equipment" WHERE "EquipmentNumberNormalized" = 'EQ-001')
            """;
        await using var connection = new NpgsqlConnection(connectionString);
        await connection.OpenAsync();
        await using var command = new NpgsqlCommand(sql, connection);
        await using var reader = await command.ExecuteReaderAsync();
        Assert.True(await reader.ReadAsync());
        Assert.Equal(1L, reader.GetInt64(0));
        Assert.Equal(1L, reader.GetInt64(1));
        Assert.Equal(1L, reader.GetInt64(2));
        Assert.Equal(1L, reader.GetInt64(3));
    }

    private static async Task AssertBorrowingLimitStateAsync(string connectionString, int studentId, int expectedActiveCount, params (int EquipmentId, bool IsAvailable)[] expectedEquipment)
    {
        await using var connection = new NpgsqlConnection(connectionString);
        await connection.OpenAsync();
        await using (var countCommand = new NpgsqlCommand("SELECT count(*) FROM \"Borrowings\" WHERE \"StudentId\" = @studentId AND \"Status\" = 'Active'", connection))
        {
            countCommand.Parameters.AddWithValue("studentId", studentId);
            Assert.Equal(expectedActiveCount, Convert.ToInt32(await countCommand.ExecuteScalarAsync()));
        }
        foreach (var expected in expectedEquipment)
        {
            await using var equipmentCommand = new NpgsqlCommand("SELECT \"IsAvailable\" FROM \"Equipment\" WHERE \"Id\" = @id", connection);
            equipmentCommand.Parameters.AddWithValue("id", expected.EquipmentId);
            Assert.Equal(expected.IsAvailable, await equipmentCommand.ExecuteScalarAsync());
        }
    }

    private static async Task AssertSingleActiveEquipmentStateAsync(string connectionString, int equipmentId, int expectedActiveCount, int otherEquipmentId, bool otherEquipmentAvailable)
    {
        await using var connection = new NpgsqlConnection(connectionString);
        await connection.OpenAsync();
        await using (var countCommand = new NpgsqlCommand("SELECT count(*) FROM \"Borrowings\" WHERE \"EquipmentId\" = @equipmentId AND \"Status\" = 'Active'", connection))
        {
            countCommand.Parameters.AddWithValue("equipmentId", equipmentId);
            Assert.Equal(expectedActiveCount, Convert.ToInt32(await countCommand.ExecuteScalarAsync()));
        }
        await using (var activeEquipmentCommand = new NpgsqlCommand("SELECT \"IsAvailable\" FROM \"Equipment\" WHERE \"Id\" = @equipmentId", connection))
        {
            activeEquipmentCommand.Parameters.AddWithValue("equipmentId", equipmentId);
            Assert.False((bool)(await activeEquipmentCommand.ExecuteScalarAsync())!);
        }
        await using var availabilityCommand = new NpgsqlCommand("SELECT \"IsAvailable\" FROM \"Equipment\" WHERE \"Id\" = @equipmentId", connection);
        availabilityCommand.Parameters.AddWithValue("equipmentId", otherEquipmentId);
        Assert.Equal(otherEquipmentAvailable, await availabilityCommand.ExecuteScalarAsync());
    }

    private static async Task AssertOptionalFieldStatePersistedAsync(string connectionString)
    {
        await using var connection = new NpgsqlConnection(connectionString);
        await connection.OpenAsync();
        const string studentSql = """
            SELECT s."Id", s."StudentNumber", s."Contact", s."IsAllowedToBorrow", b."Id", b."EquipmentId", b."Status"
            FROM "Students" s LEFT JOIN "Borrowings" b ON b."StudentId" = s."Id"
            WHERE s."Id" = 1 ORDER BY b."Id"
            """;
        await using (var command = new NpgsqlCommand(studentSql, connection))
        await using (var reader = await command.ExecuteReaderAsync())
        {
            var relationships = new List<(int BorrowingId, int EquipmentId, string Status)>();
            while (await reader.ReadAsync())
            {
                Assert.Equal(1, reader.GetInt32(0));
                Assert.Equal("ST-100", reader.GetString(1));
                Assert.True(reader.IsDBNull(2));
                Assert.True(reader.GetBoolean(3));
                relationships.Add((reader.GetInt32(4), reader.GetInt32(5), reader.GetString(6)));
            }
            Assert.Equal(new[] { (1, 1, "Active"), (2, 3, "Returned") }, relationships);
        }

        const string equipmentSql = """
            SELECT e."Id", e."EquipmentNumber", e."Description", e."IsAvailable", b."Id", b."StudentId", b."Status"
            FROM "Equipment" e LEFT JOIN "Borrowings" b ON b."EquipmentId" = e."Id"
            WHERE e."Id" = 1 ORDER BY b."Id"
            """;
        await using var equipmentCommand = new NpgsqlCommand(equipmentSql, connection);
        await using var equipmentReader = await equipmentCommand.ExecuteReaderAsync();
        Assert.True(await equipmentReader.ReadAsync());
        Assert.Equal(1, equipmentReader.GetInt32(0));
        Assert.Equal("EQ-001", equipmentReader.GetString(1));
        Assert.True(equipmentReader.IsDBNull(2));
        Assert.False(equipmentReader.GetBoolean(3));
        Assert.Equal(1, equipmentReader.GetInt32(4));
        Assert.Equal(1, equipmentReader.GetInt32(5));
        Assert.Equal("Active", equipmentReader.GetString(6));
        Assert.False(await equipmentReader.ReadAsync());
    }

    private static async Task InstallAfterWriteFailureAsync(NpgsqlConnection connection)
    {
        const string functionSql = """
            CREATE OR REPLACE FUNCTION tc6_e04_fail_after_write()
            RETURNS trigger LANGUAGE plpgsql AS $$
            BEGIN
              IF NEW."StudentId" = 4 AND NEW."EquipmentId" = 2 THEN
                RAISE EXCEPTION 'TC6 controlled failure after insert' USING ERRCODE = 'P0001';
              END IF;
              RETURN NEW;
            END;
            $$;
            """;
        await using (var functionCommand = new NpgsqlCommand(functionSql, connection))
            await functionCommand.ExecuteNonQueryAsync();
        await using var triggerCommand = new NpgsqlCommand("CREATE TRIGGER tc6_e04_fail_after_write_trigger AFTER INSERT ON \"Borrowings\" FOR EACH ROW EXECUTE FUNCTION tc6_e04_fail_after_write()", connection);
        await triggerCommand.ExecuteNonQueryAsync();
    }

    private static async Task RemoveAfterWriteFailureAsync(NpgsqlConnection connection)
    {
        await using (var triggerCommand = new NpgsqlCommand("DROP TRIGGER IF EXISTS tc6_e04_fail_after_write_trigger ON \"Borrowings\"", connection))
            await triggerCommand.ExecuteNonQueryAsync();
        await using var functionCommand = new NpgsqlCommand("DROP FUNCTION IF EXISTS tc6_e04_fail_after_write()", connection);
        await functionCommand.ExecuteNonQueryAsync();
    }

    private static async Task<long> BorrowingSequenceLastValueAsync(string connectionString)
    {
        await using var connection = new NpgsqlConnection(connectionString);
        await connection.OpenAsync();
        await using var command = new NpgsqlCommand("SELECT last_value FROM \"Borrowings_Id_seq\"", connection);
        return Convert.ToInt64(await command.ExecuteScalarAsync());
    }

    private static async Task AssertStudentRelationshipsPersistedAsync(string connectionString, int studentId)
    {
        const string sql = """
            SELECT s."Id", s."StudentNumber", s."StudentNumberNormalized", s."Name", s."Contact", s."IsAllowedToBorrow",
                   b."Id", b."StudentId", b."EquipmentId", b."Status"
            FROM "Students" s
            LEFT JOIN "Borrowings" b ON b."StudentId" = s."Id"
            WHERE s."Id" = @studentId
            ORDER BY b."Id"
            """;
        await using var connection = new NpgsqlConnection(connectionString);
        await connection.OpenAsync();
        await using var command = new NpgsqlCommand(sql, connection);
        command.Parameters.AddWithValue("studentId", studentId);
        await using var reader = await command.ExecuteReaderAsync();
        var rows = new List<(int BorrowingId, int StudentId, int EquipmentId, string Status)>();
        while (await reader.ReadAsync())
        {
            Assert.Equal(1, reader.GetInt32(0));
            Assert.Equal("ST-100", reader.GetString(1));
            Assert.Equal("ST-100", reader.GetString(2));
            Assert.Equal("Ada Cruz Updated", reader.GetString(3));
            Assert.Equal("555-0100", reader.GetString(4));
            Assert.True(reader.GetBoolean(5));
            if (!reader.IsDBNull(6))
                rows.Add((reader.GetInt32(6), reader.GetInt32(7), reader.GetInt32(8), reader.GetString(9)));
        }
        Assert.Equal(new[] { (1, 1, 1, "Active"), (2, 1, 3, "Returned") }, rows);
    }

    private static async Task AssertEligibilityTransitionPersistedAsync(string connectionString, int newBorrowingId, DateOnly returnedDate)
    {
        const string sql = """
            SELECT s."IsAllowedToBorrow", b."Id", b."EquipmentId", b."Status", b."ReturnedOn", e."IsAvailable"
            FROM "Students" s
            JOIN "Borrowings" b ON b."StudentId" = s."Id"
            JOIN "Equipment" e ON e."Id" = b."EquipmentId"
            WHERE s."Id" = 1
            ORDER BY b."Id"
            """;
        await using var connection = new NpgsqlConnection(connectionString);
        await connection.OpenAsync();
        await using var command = new NpgsqlCommand(sql, connection);
        await using var reader = await command.ExecuteReaderAsync();
        var rows = new List<(int Id, int EquipmentId, string Status, DateOnly? ReturnedDate, bool IsAvailable)>();
        while (await reader.ReadAsync())
        {
            Assert.True(reader.GetBoolean(0));
            rows.Add((reader.GetInt32(1), reader.GetInt32(2), reader.GetString(3),
                reader.IsDBNull(4) ? null : reader.GetFieldValue<DateOnly>(4), reader.GetBoolean(5)));
        }
        Assert.Equal(3, rows.Count);
        Assert.Equal((1, 1, "Returned", returnedDate, true), rows[0]);
        Assert.Equal((2, 3, "Returned", returnedDate.AddDays(-2), true), rows[1]);
        Assert.Equal((newBorrowingId, 2, "Active", (DateOnly?)null, false), rows[2]);
    }

    private static async Task AssertPersistedCheckoutAsync(string connectionString, IEnumerable<int> borrowingIds, DateOnly borrowedDate, DateOnly expectedReturnDate)
    {
        const string sql = """
            SELECT b."Id", b."StudentId", b."EquipmentId", b."BorrowedOn", b."ExpectedReturnOn", b."Status", e."IsAvailable"
            FROM "Borrowings" b
            JOIN "Equipment" e ON e."Id" = b."EquipmentId"
            WHERE b."StudentId" = 4 AND b."EquipmentId" IN (2,6)
            ORDER BY b."EquipmentId"
            """;
        await using var connection = new NpgsqlConnection(connectionString);
        await connection.OpenAsync();
        await using var command = new NpgsqlCommand(sql, connection);
        await using var reader = await command.ExecuteReaderAsync();
        var expectedIds = borrowingIds.Order().ToArray();
        var actualIds = new List<int>();
        var actualEquipmentIds = new List<int>();
        while (await reader.ReadAsync())
        {
            actualIds.Add(reader.GetInt32(0));
            Assert.Equal(4, reader.GetInt32(1));
            actualEquipmentIds.Add(reader.GetInt32(2));
            Assert.Equal(borrowedDate, reader.GetFieldValue<DateOnly>(3));
            Assert.Equal(expectedReturnDate, reader.GetFieldValue<DateOnly>(4));
            Assert.Equal("Active", reader.GetString(5));
            Assert.False(reader.GetBoolean(6));
        }
        Assert.Equal(2, actualIds.Count);
        Assert.Equal(expectedIds, actualIds.Order().ToArray());
        Assert.Equal(new[] { 2, 6 }, actualEquipmentIds);
    }

    private static async Task AssertUnknownOutcomeCheckoutPersistedAsync(string connectionString)
    {
        const string sql = """
            SELECT b."Id", b."StudentId", b."EquipmentId", b."Status", e."IsAvailable"
            FROM "Borrowings" b JOIN "Equipment" e ON e."Id" = b."EquipmentId"
            WHERE b."StudentId" = 4 AND b."EquipmentId" IN (2,6)
            ORDER BY b."EquipmentId"
            """;
        await using var connection = new NpgsqlConnection(connectionString);
        await connection.OpenAsync();
        await using var command = new NpgsqlCommand(sql, connection);
        await using var reader = await command.ExecuteReaderAsync();
        var equipmentIds = new List<int>();
        var borrowingIds = new List<int>();
        while (await reader.ReadAsync())
        {
            borrowingIds.Add(reader.GetInt32(0));
            Assert.Equal(4, reader.GetInt32(1));
            equipmentIds.Add(reader.GetInt32(2));
            Assert.Equal("Active", reader.GetString(3));
            Assert.False(reader.GetBoolean(4));
        }
        Assert.Equal(2, borrowingIds.Count);
        Assert.Equal(2, borrowingIds.Distinct().Count());
        Assert.Equal(new[] { 2, 6 }, equipmentIds);
    }

    private static async Task AssertE08PersistedStateAsync(string connectionString, int studentId, int equipmentId, int borrowingId, DateOnly today, DateOnly dueDate, bool returned)
    {
        const string sql = """
            SELECT s."StudentNumber", s."Name", s."IsAllowedToBorrow",
                   e."EquipmentNumber", e."Name", e."IsAvailable",
                   b."Id", b."StudentId", b."EquipmentId", b."BorrowedOn", b."ExpectedReturnOn", b."Status", b."ReturnedOn"
            FROM "Borrowings" b
            JOIN "Students" s ON s."Id" = b."StudentId"
            JOIN "Equipment" e ON e."Id" = b."EquipmentId"
            WHERE s."Id" = @studentId AND e."Id" = @equipmentId AND b."Id" = @borrowingId
            """;
        await using var connection = new NpgsqlConnection(connectionString);
        await connection.OpenAsync();
        await using var command = new NpgsqlCommand(sql, connection);
        command.Parameters.AddWithValue("studentId", studentId);
        command.Parameters.AddWithValue("equipmentId", equipmentId);
        command.Parameters.AddWithValue("borrowingId", borrowingId);
        await using var reader = await command.ExecuteReaderAsync();
        Assert.True(await reader.ReadAsync(), "The created and returned records must be visible on a fresh PostgreSQL connection.");
        Assert.Equal("ST-500", reader.GetString(0));
        Assert.Equal("TC6 Restart Student", reader.GetString(1));
        Assert.True(reader.GetBoolean(2));
        Assert.Equal("EQ-008", reader.GetString(3));
        Assert.Equal("TC6 Restart Camera", reader.GetString(4));
        Assert.Equal(returned, reader.GetBoolean(5));
        Assert.Equal(borrowingId, reader.GetInt32(6));
        Assert.Equal(studentId, reader.GetInt32(7));
        Assert.Equal(equipmentId, reader.GetInt32(8));
        Assert.Equal(today, reader.GetFieldValue<DateOnly>(9));
        Assert.Equal(dueDate, reader.GetFieldValue<DateOnly>(10));
        Assert.Equal(returned ? "Returned" : "Active", reader.GetString(11));
        if (returned)
            Assert.Equal(today, reader.GetFieldValue<DateOnly>(12));
        else
            Assert.True(reader.IsDBNull(12));
        Assert.False(await reader.ReadAsync());
    }
}

internal sealed class FailingTransportHandler(HttpRequestError error) : HttpMessageHandler
{
    public int RequestCount { get; private set; }

    protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
    {
        RequestCount++;
        throw new HttpRequestException(error, "Controlled transport failure before an HTTP response.");
    }
}

internal sealed class CommitThenLoseAcknowledgementHandler(HttpClient upstream, Uri apiBaseAddress) : HttpMessageHandler
{
    public int RequestCount { get; private set; }

    protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
    {
        RequestCount++;
        var path = request.RequestUri?.IsAbsoluteUri == true
            ? request.RequestUri.PathAndQuery.TrimStart('/')
            : request.RequestUri?.ToString() ?? throw new InvalidOperationException("The test request had no URI.");
        using var forwarded = new HttpRequestMessage(request.Method, new Uri(apiBaseAddress, path));
        if (request.Content is not null) forwarded.Content = request.Content;
        foreach (var header in request.Headers)
            forwarded.Headers.TryAddWithoutValidation(header.Key, header.Value);

        using var actualResponse = await upstream.SendAsync(forwarded, cancellationToken);
        if (!actualResponse.IsSuccessStatusCode)
            throw new InvalidOperationException($"The real API returned HTTP {(int)actualResponse.StatusCode} before acknowledgement-loss simulation.");
        _ = await actualResponse.Content.ReadAsByteArrayAsync(cancellationToken);
        throw new HttpRequestException(HttpRequestError.ResponseEnded, "Controlled response loss after the API completed the request.");
    }
}
