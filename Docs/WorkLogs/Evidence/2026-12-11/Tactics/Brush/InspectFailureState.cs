using System;
using UnityEngine;
using ProjectDW.Combat;
var c=UnityEngine.Object.FindAnyObjectByType<CombatController>();return $"phase={c.Model.Phase},brush={c.Model.Brush},ap={c.Model.ActionsRemaining},hp={c.Model.Target.Health},paint={c.Model.Target.PaintPercent},actor={c.Model.Painters[0].Definition.Id},selected={c.Model.SelectedPainterIndex},planning={c.Planning},planned={c.PlannedActions.Count},intent={c.Model.Intent.Name}";
