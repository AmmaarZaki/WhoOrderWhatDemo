using WhoOrderWhat.Shared.Solutions.Enums;
using WhoOrderWhat.Shared.Solutions.Interfaces.Services;
using WhoOrderWhat.Shared.Solutions.Models;
using WhoOrderWhat.Shared.Solutions.Representation;
using WhoOrderWhat.Shared.Solutions.Requests;
using WhoOrderWhat.WebApi.Solutions;
using Microsoft.AspNetCore.Mvc;
using Moq;

namespace WhoOrderWhat.UnitTests.Solutions.Controllers;

public class SolutionControllerTests
{
    private readonly Mock<ISolutionService> _solutionServiceMock;
    private readonly SolutionController _controller;

    public SolutionControllerTests()
    {
        _solutionServiceMock = new Mock<ISolutionService>();
        _controller = new SolutionController(_solutionServiceMock.Object);
    }

    private static CreateSolutionRequest GetCreateSolutionRequest(string name)
    {
        return new CreateSolutionRequest
        {
            Name = name,
            Price = 9.99m,
            Status = SolutionStatus.Active
        };
    }

    private static UpdateSolutionRequest GetUpdateSolutionRequest(string name)
    {
        return new UpdateSolutionRequest
        {
            Name = name,
            Price = 9.99m,
            Status = SolutionStatus.Active
        };
    }

    [Fact]
    public async Task GetSolutions_200_Ok()
    {
        //Arrange
        var solutions = new List<Solution>();
        _solutionServiceMock.Setup(x => x.GetSolutions()).ReturnsAsync(solutions);

        //Act
        var result = await _controller.GetSolutions();

        //Assert
        _solutionServiceMock.Verify(x => x.GetSolutions(), Times.Once());
        _solutionServiceMock.VerifyNoOtherCalls();

        var okObjectResult = Assert.IsType<OkObjectResult>(result);
        Assert.Equal(200, okObjectResult.StatusCode);
        Assert.Same(solutions, okObjectResult.Value);
    }

    [Fact]
    public async Task CreateSolution_204_NoContent()
    {
        //Arrange
        var request = GetCreateSolutionRequest("test");

        //Act
        var result = await _controller.CreateSolution(request);

        //Assert
        _solutionServiceMock.Verify(x => x.CreateSolution(It.IsAny<SolutionModel>()), Times.Once());
        _solutionServiceMock.VerifyNoOtherCalls();

        Assert.IsType<NoContentResult>(result);
    }

    [Fact]
    public async Task UpdateSolution_204_NoContent()
    {
        //Arrange
        var id = Guid.NewGuid();
        var request = GetUpdateSolutionRequest("test");

        //Act
        var result = await _controller.UpdateSolution(id, request);

        //Assert
        _solutionServiceMock.Verify(x => x.UpdateSolution(id, It.IsAny<SolutionModel>()), Times.Once());
        _solutionServiceMock.VerifyNoOtherCalls();

        Assert.IsType<NoContentResult>(result);
    }

    [Fact]
    public async Task UpdateSolutionStatus_204_NoContent()
    {
        //Arrange
        var id = Guid.NewGuid();
        const SolutionStatus status = SolutionStatus.Inactive;

        //Act
        var result = await _controller.UpdateSolutionStatus(id, status);

        //Assert
        _solutionServiceMock.Verify(x => x.UpdateSolutionStatus(id, status), Times.Once());
        _solutionServiceMock.VerifyNoOtherCalls();

        Assert.IsType<NoContentResult>(result);
    }
}
