"""Live GoPro UDP preview. Connect Windows to the camera Wi-Fi first."""
import contextlib
import queue
import threading
import time
from urllib.request import build_opener,ProxyHandler
import av
import cv2

BASE='http://10.5.5.9:8080/gopro/camera/'
http=build_opener(ProxyHandler({}))
frames=queue.Queue(maxsize=1)
finished=threading.Event()
errors=queue.Queue()

def request(path):
    with http.open(BASE+path,timeout=5) as response:
        return response.read()

def decode():
    try:
        with av.open('udp://0.0.0.0:8554?fifo_size=1000000&overrun_nonfatal=1&timeout=5000000',format='mpegts',options={'fflags':'nobuffer','flags':'low_delay','probesize':'32768','analyzeduration':'1000000'}) as container:
            for frame in container.decode(video=0):
                if finished.is_set(): break
                image=frame.to_ndarray(format='bgr24')
                with contextlib.suppress(queue.Empty): frames.get_nowait()
                frames.put_nowait(image)
    except Exception as exc:
        errors.put(str(exc))

def main():
    title='GoPro Live - Esc to close'
    request('stream/start')
    threading.Thread(target=decode,daemon=True).start()
    cv2.namedWindow(title,cv2.WINDOW_NORMAL)
    import numpy as np
    cv2.imshow(title,np.zeros((480,720,3),dtype=np.uint8))
    deadline=time.monotonic()+20
    heartbeat=time.monotonic()
    count=0
    try:
        while True:
            if not errors.empty(): raise RuntimeError(errors.get())
            try:
                frame=frames.get(timeout=0.02)
                cv2.imshow(title,frame)
                count+=1
                if count==1: print('First decoded frame:',frame.shape,flush=True)
                deadline=time.monotonic()+15
            except queue.Empty: pass
            if cv2.waitKey(1)==27 or cv2.getWindowProperty(title,cv2.WND_PROP_VISIBLE)<1: break
            if time.monotonic()>deadline: raise TimeoutError('No video frames received')
            if time.monotonic()-heartbeat>3:
                request('keep_alive');heartbeat=time.monotonic()
    finally:
        finished.set()
        with contextlib.suppress(Exception): request('stream/stop')
        cv2.destroyAllWindows()
        print('Displayed frames:',count,flush=True)

if __name__=='__main__': main()
