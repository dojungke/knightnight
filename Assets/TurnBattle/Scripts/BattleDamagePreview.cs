using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace TurnBattle
{
    // Presentation only: the battle state is not changed until a card is dropped.
    public sealed class BattleDamagePreview
    {
        sealed class EnemyVisual
        {
            public Text label;
            public Image loss;
        }
        sealed class ActionVisual
        {
            public Text health;
            public CircleGraphic circle;
            public Color normalColor;
        }
        readonly Dictionary<EnemyState, EnemyVisual> enemies = new Dictionary<EnemyState, EnemyVisual>();
        readonly Dictionary<EnemyAction, ActionVisual> actions = new Dictionary<EnemyAction, ActionVisual>();
        readonly List<EnemyState> affectedEnemies = new List<EnemyState>();
        SkillCard card;
        BattleDropTarget target;
        readonly List<EnemyAction> affectedActions = new List<EnemyAction>();
        BattleAttackForecast forecast;
        float previewStartedAt;

        public void RegisterEnemy(EnemyState enemy, Text label, Image loss)
        {
            enemies[enemy] = new EnemyVisual { label = label, loss = loss };
        }
        public void RegisterAction(EnemyAction action, Text health, CircleGraphic circle)
        {
            actions[action] = new ActionVisual { health = health, circle = circle, normalColor = circle.color };
        }
        public void SetTarget(BattleSession session, SkillCard nextCard, BattleDropTarget nextTarget)
        {
            if (card == nextCard && target == nextTarget) return;
            Clear();
            if (session == null || session.Phase != BattlePhase.Player || nextCard == null || !session.hand.Contains(nextCard) ||
                nextTarget == null || nextTarget.enemy == null || !session.CanPlay(nextCard, nextTarget.enemy, nextTarget.action)) return;
            card = nextCard; target = nextTarget;
            forecast = session.PreviewHit(card.ForEnemyTarget().ResolvedSkill(), target.enemy, target.action, card.owner, true);
            previewStartedAt = Time.unscaledTime;
            foreach (var enemy in session.enemies)
            {
                if (forecast.RemainingHealth(enemy) < enemy.Health) affectedEnemies.Add(enemy);
                foreach (var action in enemy.actions)
                    if (forecast.RemainingHealth(action) < action.Health) affectedActions.Add(action);
            }
            Tick();
        }
        public void Tick()
        {
            if (card == null || target == null) return;
            // Ease in, then breathe smoothly without hiding the predicted value.
            float elapsed = Time.unscaledTime - previewStartedAt;
            float fadeIn = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(elapsed / .2f));
            float pulse = .5f + .5f * Mathf.Sin(elapsed * (2f * Mathf.PI / 1.2f) - Mathf.PI * .5f);
            float intensity = fadeIn * Mathf.Lerp(.35f, 1f, pulse);
            Color normalText = new Color(.94f, .95f, 1f);
            Color warningText = new Color(1f, .34f, .24f);
            foreach (var action in affectedActions)
            {
                if (!actions.TryGetValue(action, out var actionView) || actionView.health == null || actionView.circle == null) continue;
                int remaining = forecast.RemainingHealth(action);
                actionView.health.text = remaining == 0 ? "BREAK!" : action.Health + " > " + remaining;
                actionView.health.color = Color.Lerp(normalText, warningText, intensity);
                actionView.circle.color = Color.Lerp(actionView.normalColor, new Color(1f, .18f, .12f), intensity * .65f);
            }
            foreach (var enemy in affectedEnemies)
            {
                if (!enemies.TryGetValue(enemy, out var visual) || visual.label == null || visual.loss == null) continue;
                int maximum = Mathf.Max(1, enemy.definition.maxHealth);
                int remaining = forecast.RemainingHealth(enemy);
                visual.label.text = remaining == 0 ? "DEFEAT!" : enemy.Health + " > " + remaining;
                visual.label.color = Color.Lerp(normalText, warningText, intensity);
                var rect = visual.loss.rectTransform;
                rect.anchorMin = new Vector2(Mathf.Clamp01(remaining / (float)maximum), 0);
                rect.anchorMax = new Vector2(Mathf.Clamp01(enemy.Health / (float)maximum), 1);
                rect.offsetMin = rect.offsetMax = Vector2.zero;
                visual.loss.color = new Color(1f, .75f, .25f, intensity * .95f);
                if (!visual.loss.gameObject.activeSelf) visual.loss.gameObject.SetActive(true);
            }
        }
        public void Clear()
        {
            foreach (var action in affectedActions)
                if (actions.TryGetValue(action, out var actionView))
                {
                    if (actionView.health != null) { actionView.health.text = action.Health.ToString(); actionView.health.color = new Color(.94f, .95f, 1f); }
                    if (actionView.circle != null) actionView.circle.color = actionView.normalColor;
                }
            foreach (var enemy in affectedEnemies)
                if (enemies.TryGetValue(enemy, out var visual))
                {
                    if (visual.label != null) { visual.label.text = enemy.Health + "/" + enemy.definition.maxHealth; visual.label.color = new Color(.94f, .95f, 1f); }
                    if (visual.loss != null) visual.loss.gameObject.SetActive(false);
                }
            card = null; target = null; forecast = null; affectedActions.Clear(); affectedEnemies.Clear();
        }
        public void Reset()
        {
            Clear(); enemies.Clear(); actions.Clear();
        }
    }
}
