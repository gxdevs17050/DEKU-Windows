"""Train an autoregressive conditional neural language model for Delta on synthetic examples only."""
import os
os.environ['OPENBLAS_NUM_THREADS']='1'
import numpy as np, re, random, base64,json
from pathlib import Path
rr=random.Random(121)
rng=np.random.default_rng(123)
vocab=['<eos>','<bos>']
tags=[]
samples=set()
def index(a,x):
 if x not in a:a.append(x)
 return a.index(x)
for line in Path('corpus.txt').read_text(encoding='utf8').splitlines():
 if not line or line.startswith('#'):continue
 kind,lang,choices=line.split(' ',2)
 for q in choices.split(' | '):
  for n in range(12):
   s=q
   if lang=='en':
    if s.startswith(('Could you ','Can you ')) and not s.startswith('Can you send the payment reference'):
     s=re.sub(r'^(?:Could|Can|Would) you ',rr.choice(['Could you ','Can you ','Would you ','Could you please ']),s)
    if 'share' in s:s=s.replace('share',rr.choice(['share','send','send over']))
    if n%3==0:s=s.replace('the timeline','the schedule').replace('target dates','dates').replace('the deliverables','the content requirements').replace('budget range','budget').replace('first draft','initial draft').replace('amount','fee')
    prefix=rr.choice(['Hi! ','Hey! ','Hello! ','Hi there! ']) if n%2 else ''
   else:
    if n%3==0:s=s.replace('Kya aap ','Aap ').replace('kar sakte hain','kar denge').replace('bata denge','bata sakte hain').replace('bhej sakte hain','share kar sakte hain')
    prefix=rr.choice(['Hi! ','Hey! ','Hello! ']) if n%2 else ''
   if kind=='stop':prefix=''
   samples.add((kind,lang,'warm' if prefix else 'direct',prefix+s))
history=5
X=[];Y=[]
for kind,lang,tone,s in sorted(samples):
 cond=[index(tags,t) for t in (kind,lang,tone,kind+'_'+lang)]
 toks=[index(vocab,t) for t in re.findall(r"[A-Za-z]+|[,.?!]",s)]
 prev=[1]*history
 for t in toks+[0]:
  X.append(cond+prev[-history:])
  Y.append(t)
  prev.append(t)
T=len(tags);V=len(vocab);H=120
X=np.array(X,dtype=np.int32)
X[:,4:]+=np.arange(history)*V+T
X=np.column_stack((X,np.array(Y,dtype=np.int32)))
X=np.unique(X,axis=0)
X,Y=X[:,:-1],X[:,-1]
print('sentences, states, words',len(samples),len(X),V,flush=True)
def init(shape):return rng.normal(0,.065,shape).astype('f')
E=init((T+V*history,H));W=init((H,V));b=np.zeros(V,'f')
params=[E,W,b]
m=[p*0 for p in params];v=[p*0 for p in params]
step=0
for ep in range(55):
 perm=rng.permutation(len(X))
 loss=0
 for start in range(0,len(X),256):
  ids=perm[start:start+256];x=X[ids];y=Y[ids]
  h=np.tanh(E[x].sum(1));z=h@W+b
  p=np.exp(z-z.max(1,keepdims=True));p/=p.sum(1,keepdims=True)
  rows=np.arange(len(ids))
  loss-=np.log(p[rows,y]+1e-9).sum()
  p[rows,y]-=1;p/=len(ids)
  dh=(p@W.T)*(1-h*h)
  de=np.zeros_like(E)
  for j in range(x.shape[1]):np.add.at(de,x[:,j],dh)
  step+=1
  lr=.012 if ep<32 else .004
  for a,u,r,g in zip(params,m,v,[de,h.T@p,p.sum(0)]):
   u*=.9;u+=.1*g;r*=.995;r+=.005*g*g
   a-=lr*((u/(1-.9**step))/(np.sqrt(r/(1-.995**step))+1e-8)+.0007*a)
 if ep%10==0 or ep==54:print(ep,loss/len(X),flush=True)
def encode(a):
 scale=float(np.max(abs(a)))/127
 return [scale,base64.b64encode(np.round(a/scale).astype('int8').tobytes()).decode()]
weights=dict(vocab=vocab,tags=tags,history=history,width=H,params=sum(a.size for a in params),matrices=[encode(a) for a in params],samples=len(samples))
Path('../model.json').write_text(json.dumps(weights,separators=(',',':')),encoding='utf8')
print(weights['params'],flush=True)
