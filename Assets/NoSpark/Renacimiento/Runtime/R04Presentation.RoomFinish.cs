using System;
using UnityEngine;

namespace NoSpark.Renacimiento.Unity
{
    public sealed partial class R04Presentation
    {
        const string RoomFinishPath = ExpeditionArt + "Pulido/";

        [Serializable]
        sealed class RoomFinishPlan
        {
            public RoomFinishPlate[] rooms;
        }

        [Serializable]
        sealed class RoomFinishPlate
        {
            public string room;
            public string art;
            public float x;
            public float y;
            public float width;
            public float height;
        }

        RoomFinishPlan roomFinishPlan;
        Texture2D roomFinishTexture;
        Sprite roomFinishSprite;

        void BuildRoomFinish(string room)
        {
            if (!FoundryExpeditionReview.RenacerOrientationSelected) return;
            if (roomFinishPlan == null)
            {
                var manifest = TravesiaProfile.Load<TextAsset>(RoomFinishPath + "plan");
                if (!manifest) throw new InvalidOperationException("Falta el registro de pintura ambiental.");
                roomFinishPlan = JsonUtility.FromJson<RoomFinishPlan>(manifest.text);
            }

            var plate = Array.Find(roomFinishPlan.rooms, candidate => candidate.room == room);
            if (plate == null) return;

            roomFinishTexture = TravesiaProfile.Load<Texture2D>(RoomFinishPath + plate.art);
            if (!roomFinishTexture) throw new InvalidOperationException("Falta la pintura de " + room);
            roomFinishSprite = Sprite.Create(roomFinishTexture,
                new Rect(0, 0, roomFinishTexture.width, roomFinishTexture.height), new Vector2(.5f, .5f), 34,
                extrude: 0, meshType: SpriteMeshType.FullRect);
            var size = new V(plate.width, plate.height);
            var renderer = Image("Pintura de contactos y paños", null, new V(plate.x, plate.y), size, -7);
            renderer.sprite = roomFinishSprite;
            Fit(renderer, size);
        }

        void ReleaseRoomFinish()
        {
            if (roomFinishSprite) UnityEngine.Object.Destroy(roomFinishSprite);
            if (roomFinishTexture) Resources.UnloadAsset(roomFinishTexture);
            roomFinishSprite = null;
            roomFinishTexture = null;
        }
    }
}
