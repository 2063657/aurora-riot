#import <AppKit/AppKit.h>
int NorthPin(int pin){
  NSWindow *w=nil;
  CGFloat best=0;
  for(NSWindow *v in NSApp.windows){
   if(!v.visible || !(v.styleMask & NSWindowStyleMaskTitled) || [v isKindOfClass:NSPanel.class])continue;
   CGFloat a=v.frame.size.width*v.frame.size.height;
   if(a>best){w=v;best=a;}
  }
  if(!w)return -1;
  w.level=pin?NSFloatingWindowLevel:NSNormalWindowLevel;
  return w.level==NSFloatingWindowLevel;
}
