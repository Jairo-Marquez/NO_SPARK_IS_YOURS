namespace NoSpark.Renacimiento.Unity
{
    // Input intent only. CombatWorld.Request revalidates every transfer at execution.
    public readonly struct ReceiverIntent
    {
        public readonly string Candidate, Selected, Reason;
        public ReceiverIntent(string candidate,string selected,string reason){Candidate=candidate;Selected=selected;Reason=reason;}
    }
    public static class ReceiverSelection
    {
        public static ReceiverIntent Evaluate(CombatWorld world,V direction,V cursor,bool mouse,string previous)
        {
            if(mouse)foreach(var enemy in world.Enemies)
                if(enemy.Alive&&V.Distance(cursor,enemy.Position)<=enemy.Radius+.16f)
                    return new ReceiverIntent("","","Apuntado a amenaza; acerca el cursor al receptor");
            string candidate="";float best=float.PositiveInfinity;
            foreach(string id in world.ReceiverIds){
                var r=world.Receiver(id);V p=world.ReceiverPosition(r),delta=p-world.Player.Position;
                float score;
                if(mouse){float distance=V.Distance(cursor,p);if(distance>(previous==id?.60f:.50f))continue;score=distance-(previous==id?.08f:0);}
                else {float dot=V.Dot(direction.normalized,delta.normalized);if(dot<(previous==id?.90f:.94f))continue;score=1-dot+delta.magnitude*.005f-(previous==id?.04f:0);}
                if(score<best){best=score;candidate=id;}
            }
            if(candidate=="")return new ReceiverIntent("","",mouse?"Acerca el cursor a un receptor":"Orienta RS hacia un receptor");
            var receiver=world.Receiver(candidate);
            string why=!receiver.Available?"Receptor no disponible":V.Distance(world.Player.Position,world.ReceiverPosition(receiver))>6?"Fuera de alcance":!world.CanSelect(receiver)?"Receptor ocluido":"Seleccionado";
            return new ReceiverIntent(candidate,why=="Seleccionado"?candidate:"",why);
        }
    }
}
