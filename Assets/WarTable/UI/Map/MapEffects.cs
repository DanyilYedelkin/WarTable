using System.Collections.Generic;
using UnityEngine;
using WarTable.Core;

namespace WarTable.UI
{
    public sealed class MapEffects : MonoBehaviour
    {
        [SerializeField] internal UiTheme _theme;
        [SerializeField] internal BattleEffectView _battlePrefab;
        [SerializeField] internal SealView _sealPrefab;
        [SerializeField] internal PieceEffectView _piecePrefab;

        private readonly List<MapEffect> _active = new List<MapEffect>();
        private ComponentPool<BattleEffectView> _battles;
        private ComponentPool<SealView> _seals;
        private ComponentPool<PieceEffectView> _pieces;
        private float _zoom;

        public void Bind()
        {
            _battles = new ComponentPool<BattleEffectView>(_battlePrefab, transform, 2);
            _seals = new ComponentPool<SealView>(_sealPrefab, transform, 1);
            _pieces = new ComponentPool<PieceEffectView>(_piecePrefab, transform, 1);
        }

        public void Battle(MapNode node)
        {
            if (UiTween.IsMotionReduced) return;
            Get(_battles).Play(node.Position, _theme.SideColor(node));
            Place();
        }

        public void Seal(MapNode target)
        {
            if (UiTween.IsMotionReduced) return;
            Get(_seals).Play(target.Position);
            Place();
        }

        public void Outcome(MapNode target, bool isVictory)
        {
            if (UiTween.IsMotionReduced) return;
            Get(_pieces).Play(target.Position, isVictory);
            Place();
        }

        public void SetZoom(float zoom)
        {
            _zoom = zoom;
            Place();
        }

        private T Get<T>(ComponentPool<T> pool) where T : MapEffect
        {
            var effect = pool.Get();
            effect.Finished ??= () =>
            {
                _active.Remove(effect);
                pool.Release(effect);
            };
            _active.Add(effect);
            return effect;
        }

        private void Place()
        {
            foreach (var effect in _active) ((RectTransform)effect.transform).anchoredPosition = effect.Position.ToVector2() * _zoom;
        }
    }
}
