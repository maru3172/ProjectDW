using System.Collections;
using ProjectDW.Combat;
using UnityEngine;

namespace ProjectDW.Presentation
{
    public sealed partial class BattleStage
    {
        int activeDefeatAnimations;

        bool IsDefeatedBody(Transform body)
        {
            int index=enemyRoots.IndexOf(body);
            return encounter!=null && index>=0 && index<encounter.Enemies.Count
                && !encounter.Enemies[index].Alive && presentedDefeats.Contains(encounter.Enemies[index]);
        }

        void BeginEffectDefeat(Transform body)
        {
            int index=enemyRoots.IndexOf(body);
            if(encounter!=null && index>=0)BeginDefeat(encounter,index);
        }

        void BeginDefeat(CombatModel model,int index)
        {
            if(index<0 || index>=enemyRoots.Count || index>=model.Enemies.Count)return;
            var state=model.Enemies[index];
            if(state.Alive || !presentedDefeats.Add(state))return;
            var body=enemyRoots[index];
            Color color=lastHitColors.TryGetValue(index,out var recent) ? recent : state.Burn>0 ? Palette.PigmentColor(Pigment.Orange) : EnemyPaint;
            activeDefeatAnimations++;
            StartCoroutine(CollapseEnemy(body,state.IsBoss,color));
        }

        IEnumerator CollapseEnemy(Transform body,bool boss,Color color)
        {
            var position=body.localPosition;var scale=body.localScale;
            try
            {
                feedback?.Emit(ImpactShape.Defeat,body.position+new Vector3(0,.75f,-.55f),color,boss ? 1.5f : 1.05f);
                yield return Animate(.46f,t=>
                {
                    if(!body)return;
                    float buckle=Mathf.SmoothStep(0,1,Mathf.Clamp01(t/.4f));
                    float vanish=Mathf.SmoothStep(0,1,Mathf.InverseLerp(.35f,1,t));
                    body.localPosition=position+new Vector3(.12f*buckle,-.12f*buckle,0);
                    body.localScale=scale*(1-vanish);
                    body.localRotation=Quaternion.Euler(0,0,-25*buckle);
                });
                if(body){body.gameObject.SetActive(false);body.localRotation=Quaternion.identity;}
            }
            finally {activeDefeatAnimations=Mathf.Max(0,activeDefeatAnimations-1);}
        }
    }
}
