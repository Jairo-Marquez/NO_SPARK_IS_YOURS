namespace NoSpark.Renacimiento.Unity {
 // Shared geometry data, no state or movement authority. The door interaction sits inside this envelope.
 public static class RoomFootprints {
  public static V Floor(bool large)=>large?new V(26,14):new V(19,9);
  public static Box[] Perimeter(bool large){
   float x=large?13.2f:9.7f,y=large?7.2f:4.7f;
   return new[]{new Box(new V(-x,0),new V(.4f,y*2+.4f)),new Box(new V(x,0),new V(.4f,y*2+.4f)),new Box(new V(0,y),new V(x*2+.4f,.4f)),new Box(new V(0,-y),new V(x*2+.4f,.4f))};
  }
 }
}
