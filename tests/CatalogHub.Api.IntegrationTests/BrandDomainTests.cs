using CatalogHub.Domain.Entities;
using Xunit;

namespace CatalogHub.Api.IntegrationTests;

public sealed class BrandDomainTests
{
    [Fact]
    public void Creation_requires_a_nonempty_id_and_a_utc_timestamp()
    {
        Assert.Throws<ArgumentException>(() => new Brand(Guid.Empty, "Acer", "acer", null, DateTime.UnixEpoch));
        Assert.Throws<ArgumentException>(() => new Brand(Guid.NewGuid(), "Acer", "acer", null, default));
        var localTime = DateTime.SpecifyKind(DateTime.UnixEpoch, DateTimeKind.Local);
        Assert.Throws<ArgumentException>(() => new Brand(Guid.NewGuid(), "Acer", "acer", null, localTime));
    }

    [Fact]
    public void Rejected_edits_leave_all_fields_and_last_update_unchanged()
    {
        var brand = new Brand(Guid.NewGuid(), "Acer", "acer", null, DateTime.UnixEpoch);
        var editedAt = DateTime.UnixEpoch.AddDays(1);
        brand.UpdateDetails("Acer Inc.", "acer-inc", "Laptop", editedAt);

        Assert.Throws<ArgumentException>(() => brand.UpdateDetails("X", " ", null, editedAt.AddDays(1)));
        Assert.Throws<ArgumentException>(() => brand.UpdateDetails(new string('a', 201), "x", null, editedAt));
        Assert.Throws<ArgumentException>(() => brand.UpdateDetails("X", new string('a', 251), null, editedAt));
        Assert.Throws<ArgumentException>(() => brand.UpdateDetails("X", "x", "\0", editedAt));
        Assert.Throws<ArgumentException>(() => brand.UpdateDetails("X", "x", null, default));

        Assert.Equal("Acer Inc.", brand.Name);
        Assert.Equal("acer-inc", brand.Slug);
        Assert.Equal("Laptop", brand.Description);
        Assert.Equal(editedAt, brand.UpdatedAt);
    }
}
