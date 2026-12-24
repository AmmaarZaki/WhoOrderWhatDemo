using WhoOrderWhat.Service.Solutions;
using WhoOrderWhat.Shared.Solutions.Enums;
using WhoOrderWhat.Shared.Solutions.Interfaces.Repositories;
using WhoOrderWhat.Shared.Solutions.Models;
using Moq;

namespace WhoOrderWhat.UnitTests.Solutions.Services;

public class SolutionServiceTests
{
    private readonly Mock<ISolutionRepository> _solutionRepositoryMock;
    private readonly SolutionService _service;

    public SolutionServiceTests()
    {
        _solutionRepositoryMock = new Mock<ISolutionRepository>();
        _service = new SolutionService(_solutionRepositoryMock.Object);
    }

    private static SolutionModel GetSolutionModel(Guid id) =>
        new() { Id = id, Name = "sol", Price = 10m, Status = SolutionStatus.Active };

    [Fact]
    public async Task GetSolutions_MapsToRepresentations()
    {
        //Arrange
        var id = Guid.NewGuid();
        _solutionRepositoryMock
            .Setup(x => x.GetSolutions())
            .ReturnsAsync(new List<SolutionModel> { GetSolutionModel(id) });

        //Act
        var result = await _service.GetSolutions();

        //Assert
        var solution = Assert.Single(result);
        Assert.Equal(id, solution.Id);
        Assert.Equal("sol", solution.Name);
        _solutionRepositoryMock.Verify(x => x.GetSolutions(), Times.Once());
    }

    [Fact]
    public async Task GetSolution_MapsToRepresentation()
    {
        //Arrange
        var id = Guid.NewGuid();
        _solutionRepositoryMock.Setup(x => x.GetSolution(id)).ReturnsAsync(GetSolutionModel(id));

        //Act
        var result = await _service.GetSolution(id);

        //Assert
        Assert.Equal(id, result.Id);
        _solutionRepositoryMock.Verify(x => x.GetSolution(id), Times.Once());
    }

    [Fact]
    public async Task CreateSolution_DelegatesToRepository()
    {
        //Arrange
        var model = GetSolutionModel(Guid.NewGuid());

        //Act
        await _service.CreateSolution(model);

        //Assert
        _solutionRepositoryMock.Verify(x => x.CreateSolution(model), Times.Once());
    }
}
