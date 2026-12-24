namespace RuleManagement.Events;

using System;
using RuleManagement.Rules;

public class RuleApplicationChangedEventArgs(IRule? rule, IRule? previousRule = null)
    : EventArgs
{
    public IRule? Rule { get; set; } = rule;
    public IRule? PreviousRule { get; set; } = previousRule;
}
