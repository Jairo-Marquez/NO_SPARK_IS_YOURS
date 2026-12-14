namespace NoSpark.Renacimiento.Unity {
 // Shared geometry data, no state or movement authority. The door interaction sits inside this envelope.
 public static class RoomFootprints {
  public static V Center(Box box)=>new V((box.xMin+box.xMax)*.5f,(box.yMin+box.yMax)*.5f);
  public static V Size(Box box)=>new V(box.xMax-box.xMin,box.yMax-box.yMin);
  public static V Floor(bool large)=>large?new V(26,14):new V(19,9);
  public static Box[] Perimeter(bool large){
   float x=large?13.2f:9.7f,y=large?7.2f:4.7f;
   return new[]{new Box(new V(-x,0),new V(.4f,y*2+.4f)),new Box(new V(x,0),new V(.4f,y*2+.4f)),new Box(new V(0,y),new V(x*2+.4f,.4f)),new Box(new V(0,-y),new V(x*2+.4f,.4f))};
  }
 }
}
