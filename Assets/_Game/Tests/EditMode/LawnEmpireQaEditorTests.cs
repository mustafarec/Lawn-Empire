using System;
using LawnEmpire.Editor.QA;
using NUnit.Framework;

namespace LawnEmpire.Tests.EditMode
{
    public sealed class LawnEmpireQaEditorTests
    {
        [Test]
        public void ActiveQaStatesHavePositiveConfigurableTimeouts()
        {
            foreach (LawnEmpireQaState state in Enum.GetValues(typeof(LawnEmpireQaState)))
            {
                if (state == LawnEmpireQaState.Idle || LawnEmpireQaStateCatalog.IsTerminal(state))
                {
                    continue;
                }

                Assert.That(
                    LawnEmpireQaStateCatalog.GetTimeoutSeconds(state),
                    Is.GreaterThan(0d),
                    state.ToString());
            }
        }
    }
}
