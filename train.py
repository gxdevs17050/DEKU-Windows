"""Train the DEKU command classifier locally. Requires Python 3 and NumPy."""
import json,re,random,math
from pathlib import Path
import numpy as np
rng=random.Random(9)
data={}
def add(kind,templates,items):
    for phrase in templates.split('|'):
        for item in items.split('|'):
            text=phrase.replace('@',item)
            data[text]=kind
            if rng.random()<.55:data[rng.choice(['hey deku ','please ','can you ','could you ','bhai ','zara ','deku ','will you '])+text]=kind
apps='spotify|brave|calculator|visual studio code|word|whatsapp|discord|notepad|settings|excel|chrome|after effects|instagram|edge|my downloads|paint|youtube'
add('app','open @|launch @|start @|bring up @|run @|fire up @|pull up @|go to @|load @|switch to @|take me to @|i need @|i want to use @|get @ running|@ kholo|@ khol do|@ chala do|@ open karo|@ start karo|khol do @|@ please|show me @|boot up @|let me use @|get me into @|@ kholna|open up @ for me|open my @',apps)
add('files','find my @|locate @|where is my @|where did i save @|find files named @|look for @ on my laptop|search files for @|search my files for @|find @ on my pc|find @ in downloads|show me my @|find file @|search downloads for @|find my file @|@ file dhundo|@ dhoondo|meri @ dhund do|@ file kahan hai|find @|show files matching @|find a file called @|search for @ in documents|look for my @','report.pdf|invoice|travel photos|python notes|presentation|java|assignment|resume|annual report|project zip|video.mp4|DEKU-Windows.zip|rrb syllabus|my essay|test.txt|excel sheet')
add('web','search @|search for @|search google for @|look up @|google @|search the web for @|find @ online|browse the web for @|@ google karo|@ search karo|web pe @ dhundo|show me results for @|search @ on google|find information about @|look for @ online|search for @ in brave|search bing for @|google pe @ search karo|search online for @','rrb exam|windows settings|python notes|train times|good laptops|how to open a file|calculator|tomorrow weather|instagram|time in paris|coffee shops|java|news|psit|brave browser|report.pdf|edge|real madrid')
add('youtube','youtube @|search youtube for @|find @ on youtube|@ youtube pe search karo|search for @ on youtube|look up @ on youtube|youtube pe @ dhundo|show me youtube videos about @|youtube search @|search @ on youtube','editing tips|how to use excel|class 10 science|sports|python|football|funny videos|maths lessons|pc builds|calculator|study videos|new laptops|review|app settings|car racing|news')
add('other','what is @|why use @|how to open @|tell me about @|what does @ do|explain @|write a note about @|do not open @|do not search @|how do i find @|delete @|uninstall @|close @|show me how to use @|is @ free|why is @ slow|i like @|what is the difference between @ and excel|how do i search for @|never open @|how can i launch @|why does @ not open|remind me to open @|how can i get @ running|can you explain @|do you know @',apps+'|report.pdf|notes|my files|a video|a file')
add('other','@','what time is it|what is your name|help|show timers|show my notes|note buy milk|draft an email|set a timer for 5 minutes|how are you|show commands|check battery|find the value of x|hey|open|start|find|search|go to sleep|clear chat|run faster|please help|why is the sky blue|thank you')
def features(s):
    w=re.findall('[a-z0-9]+',s.lower())
    return set(w+['^'+w[0]]+[a+' '+b for a,b in zip(w,w[1:])]) if w else set()
labels=sorted(set(data.values()))
rows=list(data)
fv=[features(x) for x in rows]
vocab=sorted(set.union(*fv))
idx={s:i for i,s in enumerate(vocab)}
X=np.zeros((len(rows),len(vocab)),np.float32)
Y=np.zeros((len(rows),len(labels)),np.float32)
for i,f in enumerate(fv):
    X[i,[idx[k] for k in f]]=1
    Y[i,labels.index(data[rows[i]])]=1
X/=np.maximum(np.linalg.norm(X,axis=1,keepdims=True),1)
W=np.zeros((X.shape[1],len(labels)),np.float32)
for epoch in range(190):
    z=X@W
    prob=np.exp(z-z.max(1,keepdims=True))
    prob/=prob.sum(1,keepdims=True)
    grad=X.T@(prob-Y)/len(rows)+.00008*W
    W-=70*grad
def predict(s):
    f=[idx[k] for k in features(s) if k in idx]
    score=W[f].sum(axis=0)/max(1,math.sqrt(len(f)))
    p=np.exp(score-score.max());p/=p.sum()
    return labels[p.argmax()],round(float(p.max()),3)
test={'app':['please fire up vlc','telegram kholo','bring up blender','deku open spotify for me','i want to use photoshop','start the camera app','open up spotify','launch the clock','could you switch to outlook','paint khol do please'],
'files':['find my internship certificate','locate fees.docx','where is my chemistry textbook','find my laptop invoice','search files for budget','find logo.png in downloads','search documents for essays','my resume file dhundo','find my pdf on my laptop','find file annual marks'],
'web':['google engineering colleges','search for cricket live scores','search the web for quantum computing','look up aktu dates','search for vegan recipes on google','find python courses online','delhi metro search karo','search google for windows calculator','search online for tuition','look for bicycle prices online'],
'youtube':['youtube css tutorial','find college vlogs on youtube','search youtube for beginner photography','search javascript lessons on youtube','show me youtube videos about cats'],
'other':['how to open firefox','explain the internet','do not open photoshop','why is my app slow','how do i find pdf files','write a note about spotify','do not search for weather','what is the capital of france','how can i open an app','why use discord']}
passed=total=0
for k,values in test.items():
    for value in values:
        if value in data:continue
        total+=1
        guess,p=predict(value)
        if guess==k:passed+=1
        else:print('miss',value,guess,p)
print('samples',len(data),'features',len(vocab),'held out',passed,total)
Path('intent.json').write_text(json.dumps(dict(labels=labels,n=len(data),weights={w:[round(float(t),5) for t in W[i]] for w,i in idx.items()}),separators=(',',':')))
