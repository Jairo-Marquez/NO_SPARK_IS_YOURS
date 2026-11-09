using System;
using NoSpark.H21Gameplay;
namespace NoSpark.H21Presentation
{
    // This is an observer of the actual CELULAR type, not a mirror gameplay DTO.
    public sealed class H21SnapshotBinding : IDisposable
    {
        H21Experience source;
        public H21PresentationSnapshot Current { get; private set; } = H21PresentationSnapshot.Empty;
        public H21Experience Source => source;
        public event Action<H21PresentationSnapshot> Changed;
        public event Action<string> TransientCue;
        public void Bind(H21Experience next)
        {
            if(ReferenceEquals(source,next))return;
            Dispose();source=next;
            if(!source)return;
            source.SnapshotChanged+=Receive;
            Current=source.GetSnapshot()??H21PresentationSnapshot.Empty;
            Changed?.Invoke(Current); // Initial refresh never forwards AudioCueId.
        }
        void Receive(H21PresentationSnapshot value)
        {
            if(value==null)return;
            Current=value;
            Changed?.Invoke(value);
            if(!string.IsNullOrEmpty(value.AudioCueId))TransientCue?.Invoke(value.AudioCueId);
        }
        public void Dispose()
        {
            // A destroyed Unity object still holds a managed event; don't use Unity truth here.
            if(!ReferenceEquals(source,null))source.SnapshotChanged-=Receive;
            source=null;Current=H21PresentationSnapshot.Empty;
        }
    }
}
