using NUnit.Framework;
using UnityEngine;
using WarTable.UI;

namespace WarTable.Tests
{
    public sealed class UiTweenTests
    {
        private RectTransform _target;

        [SetUp]
        public void CreateTarget() => _target = new GameObject("Target", typeof(RectTransform)).GetComponent<RectTransform>();

        [TearDown]
        public void DestroyTarget()
        {
            UiTween.IsMotionReduced = false;
            Object.DestroyImmediate(_target.gameObject);
            UiTween.Tick(0); // drops the tweens of the destroyed object
        }

        [Test]
        public void Back_OvershootsAndEndsOnTheExactValue()
        {
            UiTween.Scale(_target, 0, 1, 1, 0, Ease.Back);
            UiTween.Tick(0.7f);
            Assert.That(_target.localScale.x, Is.GreaterThan(1));
            UiTween.Tick(0.3f);
            Assert.That(_target.localScale.x, Is.EqualTo(1));
        }

        [Test]
        public void Complete_SkipsTheDelayOfChildren()
        {
            var child = new GameObject("Child", typeof(RectTransform)).GetComponent<RectTransform>();
            child.SetParent(_target, false);
            UiTween.Scale(child, 0, 1, 1, 5);
            UiTween.Complete(_target);
            UiTween.Tick(0);
            Assert.That(child.localScale.x, Is.EqualTo(1));
        }

        [Test]
        public void ReducedMotion_JumpsToTheEnd()
        {
            UiTween.IsMotionReduced = true;
            UiTween.Position(_target, Vector2.zero, new Vector2(50, 0), 1, 1);
            Assert.That(_target.anchoredPosition.x, Is.EqualTo(50));
        }
    }
}
