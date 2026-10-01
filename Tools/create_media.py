from PIL import Image,ImageDraw,ImageFont
import math,subprocess,wave,random,struct
from pathlib import Path
out=Path('Assets/CasaPatio/Audio');out.mkdir(exist_ok=True,parents=True)
font='/usr/share/fonts/TTF/DejaVuSans.ttf'
if not Path(font).exists():font='/usr/share/fonts/truetype/dejavu/DejaVuSans.ttf'
f=ImageFont.truetype(font,34);small=ImageFont.truetype(font,16)
p=subprocess.Popen(['ffmpeg','-y','-loglevel','error','-f','rawvideo','-pixel_format','rgb24','-video_size','640x360','-framerate','24','-i','-','-an','-c:v','libx264','-profile:v','baseline','-pix_fmt','yuv420p','-movflags','+faststart',str(out/'EntrePatios.mp4')],stdin=subprocess.PIPE)
for i in range(288):
 t=i/24;im=Image.new('RGB',(640,360),(20,36,36));d=ImageDraw.Draw(im)
 d.text((36,26),'ENTRE PATIOS',font=f,fill=(235,208,160));d.text((38,72),'Dos hogares. Un jardín compartido.',font=small,fill=(199,220,207))
 for x in [62,380]:
  d.rectangle((x,140,x+195,286),fill=(218,211,190));d.polygon([(x-12,140),(x+95,110),(x+207,140)],fill=(78,101,90))
  d.rectangle((x+25,186,x+73,236),fill=(72,133,146));d.rectangle((x+120,178,x+167,286),fill=(134,91,58))
 d.ellipse((275,254,365,287),fill=(94,158,159))
 for j in range(14):
  a=j*2*math.pi/14;x=320+math.cos(a)*((t*30+j*9)%38);y=255-abs(math.sin(t*3+j))*52;d.ellipse((x-2,y-3,x+2,y+3),fill=(192,225,226))
 labels=['Arquitectura para vivir','Patios que conectan','Luz, naturaleza y descanso']
 d.text((38,319),labels[int(t/4)%3],font=small,fill=(235,208,160));d.line((36,305,36+int((t/12)*568),305),fill=(98,180,149),width=3)
 p.stdin.write(im.tobytes())
p.stdin.close();assert p.wait()==0
# Pet sounds: the dog bark comes from Contexto/Musica/dogbark.mp3 (copied to Assets/CasaPatio/Audio/dog_bark.mp3).
