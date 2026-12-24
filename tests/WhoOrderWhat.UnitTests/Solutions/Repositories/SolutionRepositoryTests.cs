using WhoOrderWhat.DataAccess;
using WhoOrderWhat.DataAccess.Solutions.Entities;
using WhoOrderWhat.Repository.Solutions;
using WhoOrderWhat.Shared.Exceptions;
using WhoOrderWhat.Shared.Solutions.Enums;
using WhoOrderWhat.Shared.Solutions.Models;
using WhoOrderWhat.UnitTests.Common;
using Microsoft.EntityFrameworkCore;

namespace WhoOrderWhat.UnitTests.Solutions.Repositories;

public class SolutionRepositoryTests
{
    private static readonly TestCurrentWorkspace CurrentWorkspace = new(Guid.NewGuid());

    private static DbContextOptions<AppDbContext> NewOptions() =>
        new DbContextOptionsBuilder<AppDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;

    [Fact]
    public async Task CreateSolution_PersistsAndReturnsGeneratedId()
    {
        //Arrange
        var options = NewOptions();
        Guid returnedId;

        //Act
        await using (var context = new AppDbContext(options, CurrentWorkspace))
        {
            returnedId = await new SolutionRepository(context)
                .CreateSolution(new SolutionModel { Name = "sol", Price = 10m, Status = SolutionStatus.Active });
        }

        //Assert
        Assert.NotEqual(Guid.Empty, returnedId);
        await using (var context = new AppDbContext(options, CurrentWorkspace))
        {
            var solution = await context.Solutions.SingleAsync();
            Assert.Equal(returnedId, solution.Id);
            Assert.Equal("sol", solution.Name);
        }
    }

    [Fact]
    public async Task SolutionExists_ReturnsTrue_WhenSolutionExists()
    {
        //Arrange
        var options = NewOptions();
        var id = Guid.NewGuid();
        await using (var seed = new AppDbContext(options, CurrentWorkspace))
        {
            seed.Solutions.Add(new SolutionEntity { Id = id, Name = "sol", Price = 10m, Status = SolutionStatus.Active });
            await seed.SaveChangesAsync();
        }

        //Act & Assert
        await using var context = new AppDbContext(options, CurrentWorkspace);
        Assert.True(await new SolutionRepository(context).SolutionExists(id));
    }

    [Fact]
    public async Task SolutionExists_ReturnsFalse_WhenSolutionMissing()
    {
        //Arrange
        var options = NewOptions();
        await using var context = new AppDbContext(options, CurrentWorkspace);

        //Act & Assert
        Assert.False(await new SolutionRepository(context).SolutionExists(Guid.NewGuid()));
    }

    [Fact]
    public async Task GetSolutions_ReturnsAllSolutions()
    {
        //Arrange
        var options = NewOptions();
        await using (var seed = new AppDbContext(options, CurrentWorkspace))
        {
            seed.Solutions.AddRange(
                new SolutionEntity { Id = Guid.NewGuid(), Name = "a", Price = 1m, Status = SolutionStatus.Active },
                new SolutionEntity { Id = Guid.NewGuid(), Name = "b", Price = 2m, Status = SolutionStatus.Active });
            await seed.SaveChangesAsync();
        }

        //Act
        await using var context = new AppDbContext(options, CurrentWorkspace);
        var result = await new SolutionRepository(context).GetSolutions();

        //Assert
        Assert.Equal(2, result.Count);
    }

    [Fact]
    public async Task GetSolution_ReturnsSolution()
    {
        //Arrange
        var options = NewOptions();
        var id = Guid.NewGuid();
        await using (var seed = new AppDbContext(options, CurrentWorkspace))
        {
            seed.Solutions.Add(new SolutionEntity { Id = id, Name = "sol", Price = 10m, Status = SolutionStatus.Active });
            await seed.SaveChangesAsync();
        }

        //Act
        await using var context = new AppDbContext(options, CurrentWorkspace);
        var result = await new SolutionRepository(context).GetSolution(id);

        //Assert
        Assert.Equal(id, result.Id);
        Assert.Equal("sol", result.Name);
    }

    [Fact]
    public async Task GetSolution_Throws_WhenSolutionMissing()
    {
        //Arrange
        var options = NewOptions();
        await using var context = new AppDbContext(options, CurrentWorkspace);
        var repository = new SolutionRepository(context);

        //Act & Assert
        await Assert.ThrowsAsync<NotFoundException>(() => repository.GetSolution(Guid.NewGuid()));
    }

    [Fact]
    public async Task UpdateSolution_UpdatesFields()
    {
        //Arrange
        var options = NewOptions();
        var id = Guid.NewGuid();
        await using (var seed = new AppDbContext(options, CurrentWorkspace))
        {
            seed.Solutions.Add(new SolutionEntity { Id = id, Name = "old", Price = 1m, Status = SolutionStatus.Active });
            await seed.SaveChangesAsync();
        }

        //Act
        await using (var context = new AppDbContext(options, CurrentWorkspace))
        {
            await new SolutionRepository(context).UpdateSolution(id, new SolutionModel
            {
                Id = id,
                Name = "new",
                Price = 99m,
                Status = SolutionStatus.Inactive
            });
        }

        //Assert
        await using (var context = new AppDbContext(options, CurrentWorkspace))
        {
            var solution = await context.Solutions.SingleAsync();
            Assert.Equal("new", solution.Name);
            Assert.Equal(99m, solution.Price);
            // Status is only changed via UpdateSolutionStatus, so UpdateSolution leaves it as seeded.
            Assert.Equal(SolutionStatus.Active, solution.Status);
        }
    }

    [Fact]
    public async Task UpdateSolution_Throws_WhenSolutionMissing()
    {
        //Arrange
        var options = NewOptions();
        await using var context = new AppDbContext(options, CurrentWorkspace);
        var repository = new SolutionRepository(context);

        //Act & Assert
        await Assert.ThrowsAsync<NotFoundException>(() =>
            repository.UpdateSolution(Guid.NewGuid(), new SolutionModel { Name = "x" }));
    }

    [Fact]
    public async Task UpdateSolutionStatus_UpdatesStatus()
    {
        //Arrange
        var options = NewOptions();
        var id = Guid.NewGuid();
        await using (var seed = new AppDbContext(options, CurrentWorkspace))
        {
            seed.Solutions.Add(new SolutionEntity { Id = id, Name = "sol", Price = 10m, Status = SolutionStatus.Active });
            await seed.SaveChangesAsync();
        }

        //Act
        await using (var context = new AppDbContext(options, CurrentWorkspace))
        {
            await new SolutionRepository(context).UpdateSolutionStatus(id, SolutionStatus.Inactive);
        }

        //Assert
        await using (var context = new AppDbContext(options, CurrentWorkspace))
        {
            var solution = await context.Solutions.SingleAsync();
            Assert.Equal(SolutionStatus.Inactive, solution.Status);
        }
    }

    [Fact]
    public async Task UpdateSolutionStatus_Throws_WhenSolutionMissing()
    {
        //Arrange
        var options = NewOptions();
        await using var context = new AppDbContext(options, CurrentWorkspace);
        var repository = new SolutionRepository(context);

        //Act & Assert
        await Assert.ThrowsAsync<NotFoundException>(() =>
            repository.UpdateSolutionStatus(Guid.NewGuid(), SolutionStatus.Inactive));
    }
}
