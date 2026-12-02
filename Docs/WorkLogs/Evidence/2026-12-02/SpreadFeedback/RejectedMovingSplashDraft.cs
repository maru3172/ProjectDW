        IEnumerator PlaySplashBurst(TurnResult result,Vector3 landing,Color paint,Action<int> onSplashImpact,Func<int,bool> shouldPreviewStack)
        {
            var first=new List<int>();var seen=new HashSet<int>();
            for(int i=0;i<result.Splashes.Count;i++)
            {
                int target=result.Splashes[i].TargetIndex;
                if(target>=0 && target<enemyRoots.Count && seen.Add(target))first.Add(i);
            }
            if(first.Count==0)yield break;
            float amount=result.Reaction!=null ? (float)result.Reaction.Fullness : Mathf.Clamp01((float)result.IncomingPercent/100);
            var tint=result.Reaction!=null ? new ReactionFeedbackProfile(result.Reaction).Tint(paint) : paint;
            float coatPower=(.38f+.22f*amount)*(result.Critical ? 1.1f : 1);
            feedback?.Emit(ImpactShape.Spread,landing+Vector3.back*.55f,tint,.5f+.5f*amount);
            ClearStroke();
            foreach(var drop in droplets)ColorEffect(drop,PaintMat(tint));
            var arrived=new bool[first.Count];
            int perTarget=Mathf.Max(1,droplets.Count/first.Count);
            yield return Animate(.28f,t=>
            {
                for(int group=0;group<first.Count;group++)
                {
                    int index=first[group];var splash=result.Splashes[index];var target=enemyRoots[splash.TargetIndex];
                    var destination=target.TransformPoint(PaintCenter);
                    float arrival=.7f+.14f*group;
                    for(int d=0;d<perTarget && group*perTarget+d<droplets.Count;d++)
                    {
                        var drop=droplets[group*perTarget+d];
                        if(arrived[group]){drop.gameObject.SetActive(false);continue;}
                        float delay=arrival*.05f*d,u=Mathf.Clamp01((t-delay)/(arrival-delay));
                        float a=d*2.4f+group*.8f;
                        var fan=new Vector3(Mathf.Cos(a)*.42f,Mathf.Sin(a)*.32f,-.2f);
                        drop.position=Vector3.Lerp(landing,destination,u)+fan*(Mathf.Sin(u*Mathf.PI)+u*.18f)+Vector3.up*(Mathf.Sin(u*Mathf.PI)*(.2f+d*.05f));
                        drop.localScale=new Vector3(.7f,.95f,1)*(.75f+.18f*Mathf.Sin(a))*(.85f+.35f*amount)*(1-u*.22f);
                        var direction=destination-landing;
                        drop.rotation=StageCamera.transform.rotation*Quaternion.Euler(0,0,Mathf.Atan2(direction.y,direction.x)*Mathf.Rad2Deg-90+d*9);
                    }
                    if(!arrived[group] && t>=arrival)
                    {
                        arrived[group]=true;
                        if(splash.Reaction==null)
                        {
                            onSplashImpact?.Invoke(index);
                            feedback?.Kick(EnemyArt(target),.55f+.3f*amount,1);
                        }
                        lastHitColors[splash.TargetIndex]=tint;
                        feedback?.Emit(ImpactShape.Coat,destination+Vector3.back*.55f,tint,coatPower);
                        for(int d=0;d<perTarget && group*perTarget+d<droplets.Count;d++)droplets[group*perTarget+d].gameObject.SetActive(false);
                    }
                }
            });
            foreach(var drop in droplets)drop.gameObject.SetActive(false);
            for(int index=0;index<result.Splashes.Count;index++)
            {
                var splash=result.Splashes[index];
                if(splash.Reaction==null || splash.TargetIndex<0 || splash.TargetIndex>=enemyRoots.Count)continue;
                var secondary=enemyRoots[splash.TargetIndex];
                if(shouldPreviewStack?.Invoke(splash.TargetIndex) ?? true)yield return ShowFullStackBeforeBurst(splash.TargetIndex,splash.Reaction);
                var burst=new TurnResult(splash.Reaction.Recipe,result.Grade,splash.Damage,0,0,false,false,result.Actor,splash.TargetIndex,
                    splash.Reaction.TotalPercent,source:result.Source,reaction:splash.Reaction);
                yield return PlayReactionAccent(burst,secondary.TransformPoint(PaintCenter),null,()=>onSplashImpact?.Invoke(index),secondary);
            }
        }

