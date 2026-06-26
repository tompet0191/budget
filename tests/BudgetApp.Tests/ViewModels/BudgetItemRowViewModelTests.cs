using BudgetApp.Core.Interfaces;
using BudgetApp.Core.Models;
using BudgetApp.UI.ViewModels;
using NSubstitute;

namespace BudgetApp.Tests.ViewModels;

public class BudgetItemRowViewModelTests
{
    private static IBudgetItemRepository MockRepo() => Substitute.For<IBudgetItemRepository>();

    private static BudgetItemRowViewModel Make(
        decimal planned, bool isCompleted = false, decimal? actual = null)
    {
        var item = new BudgetItem
        {
            Name = "Test",
            PlannedAmount = planned,
            IsCompleted = isCompleted,
            ActualAmount = actual
        };
        return new BudgetItemRowViewModel(item, MockRepo());
    }

    // ── StatusLabel ──────────────────────────────────────────────────────────

    [Fact]
    public void StatusLabel_WhenNotCompleted_IsPlanned()
        => Assert.Equal("Planerad", Make(1000).StatusLabel);

    [Fact]
    public void StatusLabel_WhenCompleted_IsSpent()
        => Assert.Equal("Spenderat", Make(1000, isCompleted: true, actual: 1000).StatusLabel);

    // ── EffectiveAmount ──────────────────────────────────────────────────────

    [Fact]
    public void EffectiveAmount_WhenPlanned_IsPlannedAmount()
        => Assert.Equal(1000m, Make(1000).EffectiveAmount);

    [Fact]
    public void EffectiveAmount_WhenCompletedWithNoActual_FallsBackToPlanned()
        => Assert.Equal(1000m, Make(1000, isCompleted: true, actual: null).EffectiveAmount);

    [Fact]
    public void EffectiveAmount_WhenCompletedUnderBudget_IsActual()
        => Assert.Equal(750m, Make(1000, isCompleted: true, actual: 750).EffectiveAmount);

    [Fact]
    public void EffectiveAmount_WhenCompletedOverBudget_IsActual()
        => Assert.Equal(1500m, Make(1000, isCompleted: true, actual: 1500).EffectiveAmount);

    // ── HasVariance ──────────────────────────────────────────────────────────

    [Fact]
    public void HasVariance_WhenNotCompleted_IsFalse()
        => Assert.False(Make(1000, isCompleted: false, actual: 800).HasVariance);

    [Fact]
    public void HasVariance_WhenCompletedWithNoActual_IsFalse()
        => Assert.False(Make(1000, isCompleted: true, actual: null).HasVariance);

    [Fact]
    public void HasVariance_WhenCompletedWithActualEqualToPlanned_IsFalse()
        => Assert.False(Make(1000, isCompleted: true, actual: 1000).HasVariance);

    [Fact]
    public void HasVariance_WhenCompletedUnderBudget_IsTrue()
        => Assert.True(Make(1000, isCompleted: true, actual: 750).HasVariance);

    [Fact]
    public void HasVariance_WhenCompletedOverBudget_IsTrue()
        => Assert.True(Make(1000, isCompleted: true, actual: 1500).HasVariance);

    // ── Variance ─────────────────────────────────────────────────────────────

    [Fact]
    public void Variance_WithNoActual_IsZero()
        => Assert.Equal(0m, Make(1000, isCompleted: true, actual: null).Variance);

    [Fact]
    public void Variance_WhenUnderBudget_IsNegative()
        => Assert.Equal(-250m, Make(1000, isCompleted: true, actual: 750).Variance);

    [Fact]
    public void Variance_WhenOverBudget_IsPositive()
        => Assert.Equal(500m, Make(1000, isCompleted: true, actual: 1500).Variance);

    // ── VarianceSaved ────────────────────────────────────────────────────────

    [Fact]
    public void VarianceSaved_WhenUnderBudget_IsTrue()
        => Assert.True(Make(1000, isCompleted: true, actual: 750).VarianceSaved);

    [Fact]
    public void VarianceSaved_WhenOverBudget_IsFalse()
        => Assert.False(Make(1000, isCompleted: true, actual: 1500).VarianceSaved);

    [Fact]
    public void VarianceSaved_WhenActualEqualsPlanned_IsFalse()
        => Assert.False(Make(1000, isCompleted: true, actual: 1000).VarianceSaved);

    // ── VarianceLabel ────────────────────────────────────────────────────────

    [Fact]
    public void VarianceLabel_WhenNoVariance_IsEmpty()
        => Assert.Equal("", Make(1000, isCompleted: true, actual: 1000).VarianceLabel);

    [Fact]
    public void VarianceLabel_WhenPlanned_IsEmpty()
        => Assert.Equal("", Make(1000).VarianceLabel);

    [Fact]
    public void VarianceLabel_WhenUnderBudget_ShowsNegativeSign()
    {
        var label = Make(1000, isCompleted: true, actual: 750).VarianceLabel;
        Assert.StartsWith("−", label); // typographic minus, not hyphen
        Assert.Contains("250", label);
    }

    [Fact]
    public void VarianceLabel_WhenOverBudget_ShowsPlusSign()
    {
        var label = Make(1000, isCompleted: true, actual: 1500).VarianceLabel;
        Assert.StartsWith("+", label);
        Assert.Contains("500", label);
    }
}
