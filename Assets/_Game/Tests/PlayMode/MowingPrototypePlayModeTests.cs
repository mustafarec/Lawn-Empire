using System.Collections;
using LawnEmpire.Gameplay.Lawn;
using LawnEmpire.Gameplay.Player;
using LawnEmpire.Gameplay.Tools;
using LawnEmpire.UI;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace LawnEmpire.Tests.PlayMode
{
    public sealed class MowingPrototypePlayModeTests
    {
        [UnityTest]
        public IEnumerator PrototypeCompletesAndRestartsWithoutReloading()
        {
            AsyncOperation load = SceneManager.LoadSceneAsync("Prototype_Mowing", LoadSceneMode.Single);
            Assert.That(load, Is.Not.Null);
            yield return load;
            yield return null;

            PrototypeGameFlow flow = Object.FindFirstObjectByType<PrototypeGameFlow>();
            LawnGridController lawn = Object.FindFirstObjectByType<LawnGridController>();
            MowerMovementController mower = Object.FindFirstObjectByType<MowerMovementController>();
            PrototypeUIController ui = Object.FindFirstObjectByType<PrototypeUIController>();

            Assert.That(flow, Is.Not.Null);
            Assert.That(lawn, Is.Not.Null);
            Assert.That(mower, Is.Not.Null);
            Assert.That(ui, Is.Not.Null);
            Assert.That(flow.IsConfigured, Is.True);
            Assert.That(flow.State, Is.EqualTo(PrototypeState.Playing));

            int newlyCut = 0;
            for (int z = 0; z < lawn.Grid.LengthCells; z++)
            {
                for (int x = 0; x < lawn.Grid.WidthCells; x++)
                {
                    if (lawn.TryCutCell(x, z, out _))
                    {
                        newlyCut++;
                    }
                }
            }

            lawn.CommitCutBatch(newlyCut);
            float completionTimeout = Time.realtimeSinceStartup + 3f;
            while (flow.State != PrototypeState.Completed && Time.realtimeSinceStartup < completionTimeout)
            {
                yield return null;
            }

            Assert.That(flow.State, Is.EqualTo(PrototypeState.Completed));
            Assert.That(lawn.Grid.Progress, Is.EqualTo(1f));
            Assert.That(mower.InputEnabled, Is.False);
            Assert.That(ui.IsCompletionVisible, Is.True);
            Assert.That(ui.IsGameplayPresentationVisible, Is.False);
            Assert.That(ui.CompletionPercentageText.text, Is.EqualTo("100%"));

            ui.RestartButton.onClick.Invoke();
            yield return null;

            Assert.That(flow.State, Is.EqualTo(PrototypeState.Playing));
            Assert.That(lawn.Grid.CutCells, Is.Zero);
            Assert.That(mower.InputEnabled, Is.True);
            Assert.That(ui.IsCompletionVisible, Is.False);
            Assert.That(ui.IsGameplayPresentationVisible, Is.True);
        }
    }
}
