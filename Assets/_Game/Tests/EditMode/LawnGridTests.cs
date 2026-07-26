using System;
using LawnEmpire.Gameplay.Lawn;
using LawnEmpire.Services;
using NUnit.Framework;
using UnityEngine;

namespace LawnEmpire.Tests.EditMode
{
    public sealed class LawnGridTests
    {
        [Test]
        public void NewLawnBeginsWithZeroCutCells()
        {
            LawnGrid lawn = new LawnGrid(4, 5);

            Assert.That(lawn.CutCells, Is.Zero);
            Assert.That(lawn.Progress, Is.Zero);
        }

        [Test]
        public void CuttingUncutCellMarksItCut()
        {
            LawnGrid lawn = new LawnGrid(3, 3);

            Assert.That(lawn.TryCutCell(1, 2), Is.True);
            Assert.That(lawn.IsCut(1, 2), Is.True);
            Assert.That(lawn.CutCells, Is.EqualTo(1));
        }

        [Test]
        public void CuttingSameCellTwiceDoesNotIncreaseCount()
        {
            LawnGrid lawn = new LawnGrid(3, 3);

            Assert.That(lawn.TryCutCell(1, 1), Is.True);
            Assert.That(lawn.TryCutCell(1, 1), Is.False);
            Assert.That(lawn.CutCells, Is.EqualTo(1));
        }

        [Test]
        public void ProgressCalculationUsesLogicalCells()
        {
            LawnGrid lawn = new LawnGrid(2, 2);

            lawn.TryCutCell(0, 0);
            lawn.TryCutCell(1, 0);

            Assert.That(lawn.Progress, Is.EqualTo(0.5f));
        }

        [Test]
        public void CompletionBelowThresholdIsFalse()
        {
            LawnGrid lawn = new LawnGrid(10, 1);
            lawn.CutRectangle(0, 0, 7, 0);

            Assert.That(lawn.IsComplete(0.9f), Is.False);
        }

        [Test]
        public void CompletionAtThresholdIsTrue()
        {
            LawnGrid lawn = new LawnGrid(10, 1);
            lawn.CutRectangle(0, 0, 8, 0);

            Assert.That(lawn.IsComplete(0.9f), Is.True);
        }

        [Test]
        public void OutOfBoundsCoordinatesAreSafe()
        {
            LawnGrid lawn = new LawnGrid(2, 2);

            Assert.That(lawn.TryCutCell(-1, 0), Is.False);
            Assert.That(lawn.TryCutCell(2, 0), Is.False);
            Assert.That(lawn.IsCut(0, 2), Is.False);
            Assert.That(lawn.CutRectangle(5, 5, 8, 8), Is.Zero);
            Assert.That(lawn.CutCells, Is.Zero);
        }

        [Test]
        public void ResetRestoresEveryCellToUncut()
        {
            LawnGrid lawn = new LawnGrid(3, 3);
            lawn.CutRectangle(0, 0, 2, 2);

            lawn.Reset();

            Assert.That(lawn.CutCells, Is.Zero);
            Assert.That(lawn.Progress, Is.Zero);
            Assert.That(lawn.IsCut(1, 1), Is.False);
        }

        [Test]
        public void CuttingRectangleCutsExpectedCells()
        {
            LawnGrid lawn = new LawnGrid(5, 5);

            int newlyCut = lawn.CutRectangle(1, 1, 2, 3);

            Assert.That(newlyCut, Is.EqualTo(6));
            Assert.That(lawn.CutCells, Is.EqualTo(6));
            Assert.That(lawn.IsCut(2, 3), Is.True);
            Assert.That(lawn.IsCut(3, 3), Is.False);
        }

        [Test]
        public void InvalidConfigurationIsRejected()
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => new LawnGrid(0, 2));
            Assert.Throws<ArgumentOutOfRangeException>(() => new LawnGrid(2, 0));

            LawnGrid lawn = new LawnGrid(2, 2);
            Assert.Throws<ArgumentOutOfRangeException>(() => lawn.IsComplete(0f));
            Assert.Throws<ArgumentOutOfRangeException>(() => lawn.IsComplete(1.01f));
        }

        [Test]
        public void ThirteenHundredFiftyCellLawnRemainsIdempotentAtEdges()
        {
            LawnGrid lawn = new LawnGrid(45, 30);

            Assert.That(lawn.TotalCells, Is.EqualTo(1350));
            Assert.That(lawn.CutRectangle(-10, -10, 0, 0), Is.EqualTo(1));
            Assert.That(lawn.CutRectangle(44, 29, 50, 50), Is.EqualTo(1));
            Assert.That(lawn.CutRectangle(-10, -10, 50, 50), Is.EqualTo(1348));
            Assert.That(lawn.CutRectangle(-10, -10, 50, 50), Is.Zero);
            Assert.That(lawn.CutCells, Is.EqualTo(lawn.TotalCells));
        }

        [Test]
        public void OptionalFeedbackIsSafeWithoutAudioOrHaptics()
        {
            OptionalAudioFeedback audio = new OptionalAudioFeedback(null, null);
            NoOpHapticFeedback haptics = new NoOpHapticFeedback();

            Assert.DoesNotThrow(() => audio.PlayCut());
            Assert.DoesNotThrow(() => audio.ResetFeedback());
            Assert.DoesNotThrow(() => haptics.PlayLightImpact());
        }

        [Test]
        public void ProjectIsConfiguredForPortraitOrientation()
        {
            string projectSettingsPath = System.IO.Path.Combine(Application.dataPath, "..", "ProjectSettings", "ProjectSettings.asset");
            string projectSettings = System.IO.File.ReadAllText(projectSettingsPath);

            Assert.That(projectSettings, Does.Contain("defaultScreenOrientation: 1"));
        }
    }
}
