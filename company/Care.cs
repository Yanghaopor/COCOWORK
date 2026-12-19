namespace Coco {
    using System;

    internal sealed partial class Company {
        // A local gesture is neither a message nor a work order. Only persist
        // the last interaction and the count, separate from free-form memory.
        public void Support(int employee,int gesture){
            var p=Live(employee);
            Require(gesture>=0 && gesture<Scene.StudioStart-Scene.CareStart,L.Pick("请选择关怀动作。","Choose a gesture."));
            var count=p.CareCount;
            var last=p.LastCare;
            int previous=p.LastGesture,stress=p.Stress;
            string mood=p.Mood;
            p.LastCare=Now;p.LastGesture=gesture;
            if(count<int.MaxValue)p.CareCount++;
            p.Stress=Math.Max(0,p.Stress-1);
            if(p.Mood=="生气")p.Mood="不爽";
            else if(p.Mood=="不爽" || p.Mood=="疲惫" || p.Stress>1)p.Mood="平静";
            else if(ActiveFor(p.Id)==null)p.Mood="开心";
            try{Save();}
            catch{
                p.LastCare=last;p.LastGesture=previous;p.CareCount=count;
                p.Mood=mood;p.Stress=stress;
                throw;
            }
        }
    }
}
