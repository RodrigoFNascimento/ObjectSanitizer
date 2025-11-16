using Bogus;

namespace ObjectSanitizer.Tests.Unit;

public class SensitiveDataSanitizerTests
{
    private const string Mask = "*****";
    private readonly Faker _faker;
    private readonly SensitiveDataSanitizer _sut;

    public SensitiveDataSanitizerTests()
    {
        _faker = new();
        _sut = new();
    }

    [Fact]
    public void Sanitize_WhenRequestDoesNotHaveSensitiveData_ShouldNotSanitizeRequestData()
    {
        // Arrange
        var requestWithSensitiveData = new ObjectWithoutSensitiveData()
        {
            NonSensitiveString = _faker.Random.Word(),
            NonSensitiveInt = _faker.Random.Int(),
            NonSensitiveLong = _faker.Random.Long(),
            NonSensitiveDecimal = _faker.Random.Decimal(),
            NonSensitiveDateTime = DateTime.Now,
            NonSensitiveArray = [_faker.Random.Word()],
            NonSensitiveList = [_faker.Random.Word()],
            NonSensitiveGuid = Guid.NewGuid(),
            NonSensistiveDictionary = { { _faker.Random.Word(), _faker.Random.Word() } }
        };

        var expected = new ObjectWithoutSensitiveData()
        {
            NonSensitiveString = requestWithSensitiveData.NonSensitiveString,
            NonSensitiveInt = requestWithSensitiveData.NonSensitiveInt,
            NonSensitiveLong = requestWithSensitiveData.NonSensitiveLong,
            NonSensitiveDecimal = requestWithSensitiveData.NonSensitiveDecimal,
            NonSensitiveDateTime = requestWithSensitiveData.NonSensitiveDateTime,
            NonSensitiveArray = requestWithSensitiveData.NonSensitiveArray,
            NonSensitiveList = requestWithSensitiveData.NonSensitiveList,
            NonSensitiveGuid = requestWithSensitiveData.NonSensitiveGuid,
            NonSensistiveDictionary = requestWithSensitiveData.NonSensistiveDictionary
        };

        // Act
        var result = _sut.Sanitize(requestWithSensitiveData, Mask);

        // Assert
        Assert.Equivalent(expected, result);
    }

    [Fact]
    public void Sanitize_WhenRequestHasSensitiveData_ShouldSanitizeRequestData()
    {
        // Arrange
        var requestWithSensitiveData = new ObjectWithSensitiveData()
        {
            SensitiveString = _faker.Random.Word(),
            SensitiveInt = _faker.Random.Int(),
            SensitiveLong = _faker.Random.Long(),
            SensitiveDecimal = _faker.Random.Decimal(),
            SensitiveDateTime = DateTime.Now,
            SensitiveArray = [_faker.Random.Word()],
            SensitiveList = [_faker.Random.Word()],
            SensitiveGuid = Guid.NewGuid(),
            SensistiveDictionary = { { _faker.Random.Word(), _faker.Random.Word() } }
        };

        var expected = new ObjectWithSensitiveData()
        {
            SensitiveString = Mask,
            SensitiveInt = default,
            SensitiveLong = default,
            SensitiveDecimal = default,
            SensitiveDateTime = default,
            SensitiveArray = [],
            SensitiveList = [],
            SensitiveGuid = Guid.Empty,
            SensistiveDictionary = []
        };

        // Act
        var result = _sut.Sanitize(requestWithSensitiveData, Mask);

        // Assert
        Assert.Equivalent(expected, result);
    }
}

public sealed class ObjectWithSensitiveData
{
    [Sensitive]
    public string SensitiveString { get; set; } = string.Empty;
    [Sensitive]
    public int SensitiveInt { get; set; }
    [Sensitive]
    public long SensitiveLong { get; set; }
    [Sensitive]
    public decimal SensitiveDecimal { get; set; }
    [Sensitive]
    public DateTime SensitiveDateTime { get; set; }
    [Sensitive]
    public string[] SensitiveArray { get; set; } = [];
    [Sensitive]
    public List<string> SensitiveList { get; set; } = [];
    [Sensitive]
    public Guid SensitiveGuid { get; set; }
    [Sensitive]
    public Dictionary<string, object?> SensistiveDictionary { get; set; } = [];
}

public sealed class ObjectWithoutSensitiveData
{
    public string NonSensitiveString { get; set; } = string.Empty;
    public int NonSensitiveInt { get; set; }
    public long NonSensitiveLong { get; set; }
    public decimal NonSensitiveDecimal { get; set; }
    public DateTime NonSensitiveDateTime { get; set; }
    public string[] NonSensitiveArray { get; set; } = [];
    public List<string> NonSensitiveList { get; set; } = [];
    public Guid NonSensitiveGuid { get; set; }
    public Dictionary<string, object?> NonSensistiveDictionary { get; set; } = [];
}
