#!/usr/bin/env python3
"""Math Safari playful kids promo trailer — v4 (dynamic).
- fast, roughly beat-matched pacing (122 BPM)
- subtle punch-in zoom on every clip
- bouncing monkey mascot on title / finale / endcard
- pop-in exciting captions with a star icon
- supercharged finale: clean confetti window + star-burst particles + GREAT JOB!
- whoosh transition SFX + reward sparkle, music ducks under edge-tts VO
"""
import os, subprocess, math

HERE = os.path.dirname(os.path.abspath(__file__))
FOOT, OVL, VO = (os.path.join(HERE, d) for d in ("footage", "overlays", "vo"))
SFX, PARTS, WORK = (os.path.join(HERE, d) for d in ("sfx", "parts", "work"))
os.makedirs(WORK, exist_ok=True)

SRC = os.path.join(FOOT, "master.mp4")
OUT = os.path.join(HERE, "MathSafari_Trailer.mp4")
W, H, FPS = 1920, 1080, 30
ART = "/Users/prashantghatelwal/UnityProjects/Zeta/LittleMaths/Assets/MathSafari"
MONKEY = f"{ART}/Resources/Sprites/objects/monkey.png"
HAND = f"{ART}/Art/Hand1.png"

B = 60.0 / 122          # one beat
def beats(n): return round(n * B, 3)

# (source start, duration, caption) — home, topics, 13 templates
SEGMENTS = [
    (6.0,   beats(4), "cap_home"),
    (12.0,  beats(3.5), "cap_topics"),
    (22.3,  beats(3), "t_intro"),
    (30.3,  beats(3), "t_count"),
    (39.7,  beats(3), "t_drag"),
    (49.2,  beats(3), "t_match"),
    (57.2,  beats(3), "t_compare"),
    (65.2,  beats(3), "t_order"),
    (76.2,  beats(3), "t_line"),
    (85.2,  beats(3), "t_add"),
    (94.2,  beats(3), "t_fill"),
    (103.2, beats(3), "t_quiz"),
    (113.2, beats(3), "t_shape"),
    (121.2, beats(3), "t_find"),
    (129.7, beats(3.5), "t_sort"),
]
FINALE_SS, FINALE_RAW, FINALE_SLOW = 139.2, 1.15, 2.3
TITLE_DUR, END_DUR, PROG_DUR = beats(3), beats(6.5), beats(4)   # shorter logo

TRANSITIONS = ["fade","slideright","wipeleft","circleopen","slideup","smoothright",
               "diagtl","zoomin","wipeup","slidedown","circleclose","smoothup",
               "radial","wiperight","diagbr","fadewhite","squeezeh"]
XT = 0.30

def run(cmd):
    r = subprocess.run(cmd, capture_output=True, text=True)
    if r.returncode != 0:
        print(r.stderr[-2000:]); raise SystemExit("ffmpeg failed")

def seek_parts(ss):
    c = max(0.0, ss - 3.0); return f"{c}", f"{ss - c}"

def extract(ss, dur, tag):
    """Accurately extract a window from the master to its own clip (so zoompan /
    setpts operate on a fresh 0-based timeline — no output-seek side effects)."""
    out = os.path.join(WORK, f"raw_{tag}.mp4")
    coarse, fine = seek_parts(ss)
    run(["ffmpeg","-hide_banner","-loglevel","error","-y",
         "-ss",coarse,"-i",SRC,"-ss",fine,"-t",str(dur),
         "-r",str(FPS),"-c:v","libx264","-pix_fmt","yuv420p",out])
    return out

# subtle continuous punch-in on the whole composed frame
def zoom_expr(dur, z0=1.0, z1=1.08):
    df = max(1, int(dur * FPS))
    clamp = f"min({z0}+{z1-z0:.4f}*in/{df},{z1})" if z1 >= z0 \
            else f"max({z0}+{z1-z0:.4f}*in/{df},{z1})"
    return (f"zoompan=z='{clamp}':x='iw/2-(iw/zoom/2)':y='ih/2-(ih/zoom/2)':"
            f"d=1:s={W}x{H}:fps={FPS}")

# ease-out slide-up for captions
def cap_y(h):
    tgt = H - h - 56
    return f"if(lt(t,0.3),{H+10}+({tgt}-{H+10})*(t/0.3)*(2-(t/0.3)),{tgt})"

def scene(idx, ss, dur, cap, tap=False, monkey=False):
    raw = extract(ss, dur, f"s{idx:02d}")
    out = os.path.join(WORK, f"scene_{idx:02d}.mp4")
    inputs = ["-i", raw, "-i", os.path.join(OVL, cap + ".png")]
    fc = (
        "[0:v]setpts=PTS-STARTPTS,split=2[fg][bgsrc];"
        f"[bgsrc]scale={W}:{H}:force_original_aspect_ratio=increase,crop={W}:{H},"
        "gblur=sigma=28,eq=brightness=-0.06[bg];"
        f"[fg]scale=1566:{H}:force_original_aspect_ratio=decrease[fgs];"
        "[bg][fgs]overlay=(W-w)/2:(H-h)/2[comp];"
        f"[comp]{zoom_expr(dur)}[z];"
        f"[z][1:v]overlay=x=(W-w)/2:y='{cap_y_expr()}'[cur0]"
    )
    cur, ni = "[cur0]", 2
    if monkey:
        inputs += ["-i", MONKEY]
        fc += (f";[{ni}:v]scale=220:-1,rotate='0.16*sin(2.8*PI*t)':c=none[mkp];"
               f"{cur}[mkp]overlay=x=40:y='H-h-10-46*abs(sin(2.6*PI*t))'[mkc]")
        cur = "[mkc]"; ni += 1
    if tap:
        inputs += ["-i", HAND]
        # pronounced tap: bigger dip + a scale pulse on each down-beat
        fc += (f";[{ni}:v]scale=210:-1[hdp];"
               f"{cur}[hdp]overlay=x=W/2-38:y='H*0.38+52*abs(sin(2.6*PI*t))':"
               f"enable='gte(t,0.1)'[hdc]")
        cur = "[hdc]"; ni += 1
    fc += f";{cur}format=yuv420p[out]"
    run(["ffmpeg","-hide_banner","-loglevel","error","-y",*inputs,
         "-filter_complex",fc,"-map","[out]","-t",str(dur),
         "-r",str(FPS),"-c:v","libx264","-pix_fmt","yuv420p",out])
    return out

def cap_y_expr():
    tgt = f"(H-h-56)"
    return f"if(lt(t,0.3),{H+10}+({tgt}-{H+10})*(t/0.3)*(2-(t/0.3)),{tgt})"

def monkey_overlay(x, size=300, amp=55, spd=2.6):
    # returns (extra_input_args, filter_snippet operating on [base]->[out])
    return (["-i", MONKEY],
            f"[{{i}}:v]scale={size}:-1,rotate='0.14*sin(2.6*PI*t)':c=none[mk];"
            f"[base][mk]overlay=x={x}:y='H-h-30-{amp}*abs(sin({spd}*PI*t))'[out]")

def card(idx, png, dur, bg_ss, fade_in, fade_out, monkey_x=None, pop=False):
    out = os.path.join(WORK, f"card_{idx:02d}.mp4")
    fades = []
    if fade_in:  fades.append("fade=t=in:st=0:d=0.4")
    if fade_out: fades.append(f"fade=t=out:st={dur-0.5}:d=0.5")
    fch = ("," + ",".join(fades)) if fades else ""
    z = zoom_expr(dur, 1.12, 1.0) if pop else zoom_expr(dur, 1.0, 1.03)  # pop = reveal
    base = (
        f"[0:v]scale={W}:{H}:force_original_aspect_ratio=increase,crop={W}:{H},"
        f"gblur=sigma=30,eq=brightness=-0.10:saturation=1.1,setpts=PTS-STARTPTS[bgb];"
        f"[bgb]{z}[bgz];"
        f"[1:v]format=rgba[ov];[bgz][ov]overlay=0:0[base]"
    )
    inputs = ["-ss", str(bg_ss), "-i", SRC, "-i", os.path.join(OVL, png)]
    if monkey_x is not None:
        mk_in, mk_fc = monkey_overlay(monkey_x)
        inputs += mk_in
        fc = base + ";" + mk_fc.format(i=2) + f";[out]format=yuv420p{fch}[v]"
    else:
        fc = base + f";[base]format=yuv420p{fch}[v]"
    run(["ffmpeg","-hide_banner","-loglevel","error","-y",*inputs,
         "-filter_complex",fc,"-map","[v]","-t",str(dur),
         "-r",str(FPS),"-c:v","libx264","-pix_fmt","yuv420p",out])
    return out

def finale():
    out = os.path.join(WORK, "finale.mp4")
    dur = FINALE_RAW * FINALE_SLOW
    raw = extract(FINALE_SS, FINALE_RAW, "fin")
    burst = os.path.join(OVL, "b_great.png")
    parts = os.path.join(PARTS, "burst_%03d.png")
    # inputs: 0=finale window 1=parts seq 2=GREAT JOB 3=monkey
    fc = (
        f"[0:v]setpts={FINALE_SLOW}*(PTS-STARTPTS),split=2[fg][bgsrc];"
        f"[bgsrc]scale={W}:{H}:force_original_aspect_ratio=increase,crop={W}:{H},gblur=sigma=28,eq=brightness=-0.06[bg];"
        f"[fg]scale=1566:{H}:force_original_aspect_ratio=decrease[fgs];"
        "[bg][fgs]overlay=(W-w)/2:(H-h)/2[comp];"
        "[1:v]format=rgba,fps=30[pt];[comp][pt]overlay=0:0:eof_action=pass[p1];"
        "[3:v]scale=340:-1,rotate='0.2*sin(3.6*PI*t)':c=none[mk];[p1][mk]overlay=x=W-w-60:y='H-h-10-120*abs(sin(3.2*PI*t))'[p2];"
        "[2:v]scale=iw*0.85:-1[gjw];"
        "[p2][gjw]overlay=x=(W-w)/2:y='if(lt(t,0.45),110-45*(1-t/0.45),110)':enable='gte(t,0.1)'[out];"
        "[out]format=yuv420p[v]"
    )
    run(["ffmpeg","-hide_banner","-loglevel","error","-y",
         "-i",raw,
         "-framerate","30","-i",parts,
         "-i",burst,"-i",MONKEY,
         "-filter_complex",fc,"-map","[v]","-t",str(dur),
         "-r",str(FPS),"-c:v","libx264","-pix_fmt","yuv420p",out])
    return out

def main():
    clips, durs = [], []
    # title: no black frame (fade_in=False) + a pop reveal, monkey bounces
    clips.append(card(0,"title.png",TITLE_DUR,5,fade_in=False,fade_out=False,monkey_x="70",pop=True))
    durs.append(TITLE_DUR)
    # home + topics (menus)
    for i in (0,1):
        ss,dur,cap = SEGMENTS[i]
        clips.append(scene(i+1,ss,dur,cap)); durs.append(dur)
    # learning-journey card
    clips.append(card(1,"progression.png",PROG_DUR,12,fade_in=False,fade_out=False)); durs.append(PROG_DUR)
    # templates: finger tap on all; monkey mascot peeks on a few
    MONK = {"t_intro","t_count","t_add","t_shape","t_find"}
    for i in range(2,len(SEGMENTS)):
        ss,dur,cap = SEGMENTS[i]
        # finger tap only on the first two activities
        clips.append(scene(i+1,ss,dur,cap,tap=(i < 4),monkey=(cap in MONK))); durs.append(dur)
    clips.append(finale()); durs.append(FINALE_RAW*FINALE_SLOW)
    clips.append(card(98,"endcard.png",END_DUR,5,fade_in=False,fade_out=True,monkey_x="W-370")); durs.append(END_DUR)

    # xfade chain + track start/transition times
    inputs=[]
    for c in clips: inputs+=["-i",c]
    fc, prev, cum = "", "[0:v]", durs[0]
    starts=[0.0]; trans_t=[]
    for j in range(1,len(clips)):
        off=cum-XT; trans_t.append(off)
        tr=TRANSITIONS[(j-1)%len(TRANSITIONS)]
        fc+=f"{prev}[{j}:v]xfade=transition={tr}:duration={XT}:offset={off:.3f}[x{j}];"
        prev=f"[x{j}]"; starts.append(cum-XT); cum=cum+durs[j]-XT
    total=cum; fc+=f"{prev}format=yuv420p[v]"
    silent=os.path.join(WORK,"xfaded.mp4")
    run(["ffmpeg","-hide_banner","-loglevel","error","-y",*inputs,
         "-filter_complex",fc,"-map","[v]","-r",str(FPS),
         "-c:v","libx264","-pix_fmt","yuv420p",silent])
    finale_start = starts[-2]

    # ---- audio ----
    music=os.path.join(HERE,"music.wav")
    a_in=[os.path.join(VO,"vo_intro.mp3"),os.path.join(VO,"vo_topics.mp3"),os.path.join(VO,"vo_end.mp3")]
    whoosh=os.path.join(SFX,"whoosh.wav"); spark=os.path.join(SFX,"sparkle.wav")
    d_intro = 2300
    d_topics = 6700                       # after intro VO finishes (~4.1s clip)
    d_end = int((total-4.9)*1000)
    Nw=len(trans_t)
    # input indices: 0 sil,1 vo_i,2 vo_t,3 vo_e,4 music,5 whoosh,6 sparkle
    afc=(
        f"[1:a]aresample=44100,aformat=channel_layouts=stereo,adelay={d_intro}|{d_intro},volume=2.3[a1];"
        f"[2:a]aresample=44100,aformat=channel_layouts=stereo,adelay={d_topics}|{d_topics},volume=2.3[a2];"
        f"[3:a]aresample=44100,aformat=channel_layouts=stereo,adelay={d_end}|{d_end},volume=2.3[a3];"
        f"[a1][a2][a3]amix=inputs=3:normalize=0,asplit=2[voA][voB];"
        f"[4:a]atrim=duration={total:.3f},asetpts=PTS-STARTPTS,volume=1.0[mus];"
        f"[mus][voB]sidechaincompress=threshold=0.03:ratio=8:attack=15:release=350[musd];"
    )
    # whoosh copies
    afc+=f"[5:a]aresample=44100,aformat=channel_layouts=stereo,asplit={Nw}" + "".join(f"[w{k}]" for k in range(Nw)) + ";"
    for k,tt in enumerate(trans_t):
        afc+=f"[w{k}]adelay={int(tt*1000)}|{int(tt*1000)},volume=0.5[wd{k}];"
    fin_ms=int(finale_start*1000)
    afc+=f"[6:a]aresample=44100,aformat=channel_layouts=stereo,adelay={fin_ms}|{fin_ms},volume=0.8[sp];"
    afc+=f"[7:a]aresample=44100,aformat=channel_layouts=stereo,adelay={fin_ms+120}|{fin_ms+120},volume=1.7[wh];"
    afc+="".join(f"[wd{k}]" for k in range(Nw))+"[sp][wh]"+f"amix=inputs={Nw+2}:normalize=0[sfx];"
    afc+=(f"[musd][voA][sfx]amix=inputs=3:normalize=0[mix];"
          f"[mix]afade=t=out:st={total-1.2:.3f}:d=1.2,alimiter=limit=0.95[a]")
    woohoo=os.path.join(VO,"vo_woohoo.mp3")
    run(["ffmpeg","-hide_banner","-loglevel","error","-y",
         "-i",silent,"-i",a_in[0],"-i",a_in[1],"-i",a_in[2],
         "-i",music,"-i",whoosh,"-i",spark,"-i",woohoo,
         "-filter_complex",afc,"-map","0:v","-map","[a]",
         "-c:v","copy","-c:a","aac","-b:a","192k","-shortest",OUT])
    print(f"TRAILER: {OUT}  (~{total:.1f}s, {len(clips)} clips)")

if __name__=="__main__":
    main()
