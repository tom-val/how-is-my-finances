using HowAreMyFinances.Api.Domain;
using Xunit;

namespace HowAreMyFinances.Api.Tests.Domain;

public class InsuranceDocumentEntityTests
{
    private const long MaxSize = 10 * 1024 * 1024;

    [Theory]
    [InlineData("application/pdf")]
    [InlineData("image/jpeg")]
    [InlineData("image/png")]
    public void Create_WithAllowedType_ReturnsSuccess(string contentType)
    {
        Assert.Equal(contentType, InsuranceDocumentEntity.Create("polisas", contentType, 1).Value!.ContentType);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("text/html")]
    [InlineData("image/svg+xml")]
    public void Create_WithOtherType_ReturnsFailure(string? contentType)
    {
        Assert.Contains("PDF", InsuranceDocumentEntity.Create("polisas.html", contentType, 1).Error!);
    }

    [Theory]
    [InlineData(null)]
    [InlineData(" ")]
    [InlineData("\r\n")]
    public void Create_WithoutFileName_ReturnsFailure(string? fileName)
    {
        Assert.Contains("File name", InsuranceDocumentEntity.Create(fileName, "application/pdf", 1).Error!);
    }

    [Fact]
    public void Create_CleansFileName()
    {
        Assert.Equal("Kasko polisas.pdf",
            InsuranceDocumentEntity.Create(" Kasko\r\n polisas.pdf ", "application/pdf", 1).Value!.FileName);
    }

    [Fact]
    public void Create_WithTooLongFileName_ReturnsFailure()
    {
        Assert.True(InsuranceDocumentEntity.Create(new string('a', 200), "application/pdf", 1).IsSuccess);
        Assert.False(InsuranceDocumentEntity.Create(new string('a', 201), "application/pdf", 1).IsSuccess);
    }

    [Theory]
    [InlineData(0, false)]
    [InlineData(1, true)]
    [InlineData(MaxSize, true)]
    [InlineData(MaxSize + 1, false)]
    public void Create_ChecksSize(long size, bool expected)
    {
        Assert.Equal(expected, InsuranceDocumentEntity.Create("a.pdf", "application/pdf", size).IsSuccess);
    }
}
