using EaglesJungscharen.Azure.ChurchToolIDPServices.Models;
using FluentAssertions;

namespace EaglesJungscharen.Azure.ChurchToolIDPServices.Tests.Models;

public class FunctionChurchToolReferenceContextTests
{
    [Fact]
    public async Task Get_WhenNotSet_ThrowsInvalidOperationException()
    {
        // AsyncLocal-Isolation: SuppressFlow muss auf demselben Thread erzeugt und aufgehoben werden,
        // daher try/finally statt using var (await würde den Thread wechseln).
        Task task;
        var flow = ExecutionContext.SuppressFlow();
        try
        {
            task = Task.Run(() =>
            {
                var context = new FunctionChurchToolReferenceContext();
                var act = () => context.ChurchToolIDPReferenceId;
                act.Should().Throw<InvalidOperationException>()
                    .WithMessage("*not set*");
            });
        }
        finally
        {
            flow.Undo();
        }

        await task;
    }

    [Fact]
    public async Task Set_ThenGet_ReturnsSameValue()
    {
        const string expected = "ref-abc-123";

        Task task;
        var flow = ExecutionContext.SuppressFlow();
        try
        {
            task = Task.Run(() =>
            {
                FunctionChurchToolReferenceContext.Set(expected);
                var context = new FunctionChurchToolReferenceContext();
                context.ChurchToolIDPReferenceId.Should().Be(expected);
            });
        }
        finally
        {
            flow.Undo();
        }

        await task;
    }

    [Fact]
    public async Task AsyncLocal_IsIsolatedAcrossIndependentTasks()
    {
        string? result1 = null;
        string? result2 = null;

        Task t1;
        using (ExecutionContext.SuppressFlow())
        {
            t1 = Task.Run(async () =>
            {
                FunctionChurchToolReferenceContext.Set("ref-task-1");
                await Task.Delay(20); // anderen Task einleiten lassen
                result1 = new FunctionChurchToolReferenceContext().ChurchToolIDPReferenceId;
            });
        }

        Task t2;
        using (ExecutionContext.SuppressFlow())
        {
            t2 = Task.Run(async () =>
            {
                FunctionChurchToolReferenceContext.Set("ref-task-2");
                await Task.Delay(20);
                result2 = new FunctionChurchToolReferenceContext().ChurchToolIDPReferenceId;
            });
        }

        await Task.WhenAll(t1, t2);

        result1.Should().Be("ref-task-1");
        result2.Should().Be("ref-task-2");
    }
}
