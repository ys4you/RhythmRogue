using UnityEngine;
using UnityEngine.UI;
using RhythmRogue.Core;

namespace RhythmRogue.UI
{
    /// <summary>
    /// Shows how many Encore tokens the player holds. Lives in the scene as the EncoreTokenCounter prefab:
    /// put it on a canvas and it updates live when tokens are gained or spent.
    /// </summary>
    public class EncoreTokenCounter : MonoBehaviour
    {
        [SerializeField] private RunState _runState;
        [SerializeField] private Text _amountText;
        [Tooltip("{0} is replaced by the token count.")]
        [SerializeField] private string _format = "Encore tokens: {0}";

        private void OnEnable()
        {
            if (_runState == null) return;
            _runState.OnEncoreTokensChanged += OnChanged;
            Refresh();
        }

        private void OnDisable()
        {
            if (_runState != null) _runState.OnEncoreTokensChanged -= OnChanged;
        }

        private void OnChanged(int total, int delta) => Refresh();

        /// <summary>Redraw the count from the RunState.</summary>
        public void Refresh()
        {
            if (_amountText != null && _runState != null) _amountText.text = string.Format(_format, _runState.EncoreTokens);
        }
    }
}
