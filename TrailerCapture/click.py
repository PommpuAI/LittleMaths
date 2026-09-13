import sys, time, Quartz
x, y = float(sys.argv[1]), float(sys.argv[2])
def click(x, y):
    for down, up in [(Quartz.kCGEventLeftMouseDown, Quartz.kCGEventLeftMouseUp)]:
        e = Quartz.CGEventCreateMouseEvent(None, down, (x, y), Quartz.kCGMouseButtonLeft)
        Quartz.CGEventPost(Quartz.kCGHIDEventTap, e)
        time.sleep(0.05)
        e = Quartz.CGEventCreateMouseEvent(None, up, (x, y), Quartz.kCGMouseButtonLeft)
        Quartz.CGEventPost(Quartz.kCGHIDEventTap, e)
# move then click
mv = Quartz.CGEventCreateMouseEvent(None, Quartz.kCGEventMouseMoved, (x,y), Quartz.kCGMouseButtonLeft)
Quartz.CGEventPost(Quartz.kCGHIDEventTap, mv); time.sleep(0.1)
click(x, y)
print(f"clicked {x},{y}")
