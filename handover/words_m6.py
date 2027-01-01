import json,sys,os
D='Assets/_Game/Data/'
WHO={'SHR':'Sheru','SAP':'Sapuwa','DAD':'Chunni Dada','AMA':'Sarpanch Amma','BHO':'Bholu'}
def L(id,text,say='',look='',gesture='',sound=''):
    d=dict(who=WHO[id[:3]],text=text)
    if sound: return id,dict(d,sound=sound)
    assert len(text.split())==len(say.split()),(id,len(text.split()),len(say.split()))
    d['say']=say
    if look: d['look']=look.split()
    if gesture: d['gesture']=gesture
    for c in look.split(): assert int(c.split('@')[1])<len(text.split()),(id,c)
    return id,d
def put(name,lines,talks,choices=None,rules=None,rank=None):
    j=dict(lines=dict(lines),talks=talks)
    if rank: j['rank']=rank
    if rules: j['rules']=rules
    if choices: j['choices']=choices
    json.dump(j,open(D+'dialogue/'+name+'.json','w'),ensure_ascii=False,indent='\t'); open(D+'dialogue/'+name+'.json','a').write('\n')
def O(l,t): return dict(label=l,then=t)
def mission(file,id,title,after,frm,money,bonus,tale,steps):
    m=dict(id=id,title=title,after=after,**{'from':frm},money=money,bonus=bonus,tale=tale,steps=[dict(id=a,text=b,target=c) for a,b,c in steps])
    json.dump(m,open(D+'missions/'+file+'.json','w'),ensure_ascii=False,indent='\t')
A=dict(rank='ambient')

# run in SapuwaUnity/:  python3 ../handover/words_m6.py
put('m13_village_grand_prix',[
 L('SHR_M13_001','Beta! Mele ka hero theek hai. Par race ka raja kaun?','बेटा! मेले का हीरो ठीक है। पर रेस का राजा कौन?','grin@0 smug@6','talk'),
 L('SAP_M13_001','Main! Teen pahiye, ek horn, aur poora confidence.','मैं! तीन पहिये, एक हॉर्न, और पूरा कॉन्फ़िडेंस।','smug@0 grin@6','talk'),
 L('SHR_M13_002','Mere paas bhi gaadi hai. Bina petrol, bina horn.','मेरे पास भी गाड़ी है। बिना पेट्रोल, बिना हॉर्न।','smug@0','talk'),
 L('SAP_M13_002','Yeh toh Bholu hai! Aur yeh thela kiska hai?','ये तो भोलू है! और ये ठेला किसका है?','shocked@0 neutral@4','talk'),
 L('SHR_M13_003','Teen chakkar, beta. Jo pehle aaya, wahi raja.','तीन चक्कर, बेटा। जो पहले आया, वही राजा।','smug@0 grin@3','talk'),
 L('SHR_M13_004','Phir se? Bholu abhi garam bhi nahi hua!','फिर से? भोलू अभी गरम भी नहीं हुआ!','laugh@0 smug@2','talk'),
 L('SHR_M13_010','Ek... do... Bholu, bhaag!','एक... दो... भोलू, भाग!','smug@0 grin@2'),
 L('SAP_M13_010','Phir teen nahi bola! Yeh iski purani aadat hai!','फिर तीन नहीं बोला! ये इसकी पुरानी आदत है!','angry@0'),
 L('SAP_M13_011','Ek chakkar poora! Pahiye garam, dimaag thanda.','एक चक्कर पूरा! पहिये गरम, दिमाग़ ठंडा।','grin@0 smug@5'),
 L('SAP_M13_012','Aakhri chakkar! Horn bajao, raasta khaali karao!','आख़िरी चक्कर! हॉर्न बजाओ, रास्ता ख़ाली कराओ!','grin@0'),
 L('SHR_M13_020','Bholu! Abhi ghaas nahi! Race chal rahi hai!','भोलू! अभी घास नहीं! रेस चल रही है!','angry@0 scared@4'),
 L('SAP_M13_020','Wah! Bholu ne pit stop le liya!','वाह! भोलू ने पिट स्टॉप ले लिया!','laugh@0'),
 L('SAP_M13_021','Namaste Sheru Bhai! Chai pe milte hain!','नमस्ते शेरू भाई! चाय पे मिलते हैं!','grin@0 smug@3'),
 L('SHR_M13_021','Side de, beta! Sher ka thela aa raha hai!','साइड दे, बेटा! शेर का ठेला आ रहा है!','grin@0'),
 L('SHR_M13_022','Petrol khatam? Mera wala toh ghaas pe chalta hai!','पेट्रोल ख़त्म? मेरा वाला तो घास पे चलता है!','laugh@0 smug@2'),
 L('SHR_M13_030','Ruko! Pehle photo dekhni padegi. Kisi ne li hai?','रुको! पहले फ़ोटो देखनी पड़ेगी। किसी ने ली है?','shocked@0 peer@5','talk'),
 L('SAP_M13_030','Photo mein bhi main hi aage hoon, Sheru Bhai.','फ़ोटो में भी मैं ही आगे हूँ, शेरू भाई।','smug@0 grin@7','talk'),
 L('SHR_M13_031','Theek hai, raja tu. Par baal mere zyada achhe hain.','ठीक है, राजा तू। पर बाल मेरे ज़्यादा अच्छे हैं।','sad@0 smug@4','talk'),
 L('SHR_M13_032','Do jhande laga diye hain. Ab roz race hogi!','दो झंडे लगा दिए हैं। अब रोज़ रेस होगी!','grin@0','talk'),
 L('SHR_M13_040','Dekha? Ek bail ki taaqat, aur ek sher ka style!','देखा? एक बैल की ताक़त, और एक शेर का स्टाइल!','laugh@0 smug@6','talk'),
 L('SAP_M13_040','Bail jeeta hai. Tum toh bas khade the!','बैल जीता है। तुम तो बस खड़े थे!','angry@0 smug@3','talk'),
],{
 'm13_start':[['SHR_M13_001','SAP_M13_001','SHR_M13_002','SAP_M13_002','SHR_M13_003']],'m13_again':[['SHR_M13_004']],
 'm13_count':[['SHR_M13_010']],'m13_go':[['SAP_M13_010']],'m13_lap':[['SAP_M13_011']],'m13_last':[['SAP_M13_012']],
 'm13_grass':[['SHR_M13_020','SAP_M13_020']],'m13_past':[['SAP_M13_021']],'m13_passed':[['SHR_M13_021'],['SHR_M13_022']],
 'm13_won':[['SHR_M13_030','SAP_M13_030','SHR_M13_031','SHR_M13_032']],'m13_lost':[['SHR_M13_040','SAP_M13_040']],
},rules={k:dict(rank='mission') for k in ['m13_go','m13_lap','m13_last','m13_grass','m13_past','m13_passed']}|{k:dict(rank='story') for k in ['m13_start','m13_again','m13_count','m13_won','m13_lost']})
put('race_cup',[
 L('SAP_CUP_001','Ghadi taiyaar, main bhi taiyaar. Kaunsa raasta?','घड़ी तैयार, मैं भी तैयार। कौनसा रास्ता?','smug@0 grin@5','talk'),
 L('SAP_CUP_002','Chhota raasta, badi izzat!','छोटा रास्ता, बड़ी इज़्ज़त!','grin@0'),
 L('SAP_CUP_003','Poora gaon ghoomna hai. Petrol Dada se udhaar!','पूरा गाँव घूमना है। पेट्रोल दादा से उधार!','grin@0 smug@4'),
 L('SAP_CUP_004','Ulta chakkar! Seedha toh sab chala lete hain.','उल्टा चक्कर! सीधा तो सब चला लेते हैं।','smug@0'),
 L('SAP_CUP_010','Sona! Ab horn bhi sone ka lagwaunga!','सोना! अब हॉर्न भी सोने का लगवाऊँगा!','grin@0 laugh@2'),
 L('SAP_CUP_011','Chaandi! Sona bas zara sa door tha.','चाँदी! सोना बस ज़रा सा दूर था।','grin@0 sad@3'),
 L('SAP_CUP_012','Kaansa! Chalo, thaali toh ban jaayegi.','काँसा! चलो, थाली तो बन जाएगी।','grin@0 smug@2'),
 L('SAP_CUP_013','Ghadi jeet gayi. Uske toh pahiye bhi nahi hain!','घड़ी जीत गई। उसके तो पहिये भी नहीं हैं!','sad@0 angry@4'),
],{
 'cup_ask':[['SAP_CUP_001','?cup_way']],'cup_small':[['SAP_CUP_002']],'cup_big':[['SAP_CUP_003']],'cup_back':[['SAP_CUP_004']],
 'cup_gold':[['SAP_CUP_010']],'cup_silver':[['SAP_CUP_011']],'cup_bronze':[['SAP_CUP_012']],'cup_none':[['SAP_CUP_013']],
},choices={'cup_way':[O('Chhota chakkar','cup_small'),O('Bada chakkar','cup_big'),O('Ulta chakkar','cup_back')]})
mission('m13_village_grand_prix','M13','Village Grand Prix','M12','sheru',150,0,'Teen chakkar, ek bail, aur ek raja jo sirf khada tha.',[('race','Drive through the rings','race_ring')])
for id,t in (('cup_small','Chhota Chakkar'),('cup_big','Bada Chakkar'),('cup_back','Ulta Chakkar')):
    json.dump(dict(id=id,title=t,after='M13',**{'from':''},money=10,bonus=0,game=True,tale='',steps=[dict(id='race',text='Rings',target='race_ring')]),open(D+'missions/'+id+'.json','w'),ensure_ascii=False,indent='\t')

put('m14_murgi_pakdo',[
 L('DAD_M14_001','Beta! Tokri ulat gayi. Meri murgiyan poore gaon mein!','बेटा! टोकरी उलट गई। मेरी मुर्गियाँ पूरे गाँव में!','scared@0','talk'),
 L('SAP_M14_001','Kitni hain? Aur kaat-ti toh nahi hain na?','कितनी हैं? और काटती तो नहीं हैं ना?','neutral@0 scared@2','talk'),
 L('DAD_M14_002','Chhe hain. Yeh daana phenk, phir dheere se pakad.','छह हैं। ये दाना फेंक, फिर धीरे से पकड़।','neutral@0 smug@5','give'),
 L('DAD_M14_003','Aur haan, Raja se bach ke rehna.','और हाँ, राजा से बच के रहना।','smug@0','talk'),
 L('SAP_M14_002','Raja? Kaun Raja?','राजा? कौन राजा?','shocked@0 neutral@1','talk'),
 L('DAD_M14_004','Pata chal jaayega, beta. Bahut jaldi.','पता चल जाएगा, बेटा। बहुत जल्दी।','grin@0','laugh'),
 L('SAP_M14_010','Ek pakdi! Seedha tokri mein. Kya nishaana hai!','एक पकड़ी! सीधा टोकरी में। क्या निशाना है!','grin@0 smug@5'),
 L('SAP_M14_011','Do! Yeh wali toh Sheru Bhai jaisi dikhti hai.','दो! ये वाली तो शेरू भाई जैसी दिखती है।','grin@0 laugh@4'),
 L('SAP_M14_012','Teen! Aadha kaam, poori saans khatam.','तीन! आधा काम, पूरी साँस ख़त्म।','grin@0 sad@3'),
 L('SAP_M14_013','Chaar! Isne mujhe anda dikhaya. Matlab zero!','चार! इसने मुझे अंडा दिखाया। मतलब ज़ीरो!','grin@0 shocked@6'),
 L('SAP_M14_014','Paanch! Bas ek bachi hai. Sabse chaalaak wali.','पाँच! बस एक बची है। सबसे चालाक वाली।','grin@0 smug@5'),
 L('SAP_M14_020','Arre ruko! Main saanp hoon, kasaai nahi!','अरे रुको! मैं साँप हूँ, क़साई नहीं!','shocked@0'),
 L('SAP_M14_021','Itni tez? Inhe Olympics mein bhejo!','इतनी तेज़? इन्हें ओलंपिक में भेजो!','shocked@0 grin@2'),
 L('SAP_M14_022','Aao aao! Muft ka khaana hai!','आओ आओ! मुफ़्त का खाना है!','grin@0'),
 L('SAP_M14_030','Yeh hai Raja?! Dada! Dada, bachao!','ये है राजा?! दादा! दादा, बचाओ!','shocked@0 scared@3'),
 L('SAP_M14_031','Aah! Peeche se waar? Yeh toh gunda hai!','आह! पीछे से वार? ये तो गुंडा है!','shocked@0 angry@4'),
 L('SAP_M14_032','Maaf karo, Raja ji! Murgiyan aapki hi hain!','माफ़ करो, राजा जी! मुर्गियाँ आपकी ही हैं!','scared@0'),
 L('DAD_M14_010','Raja! Bas. Chal, andar.','राजा! बस। चल, अंदर।','neutral@0','talk'),
 L('SAP_M14_040','Bas itna? Ek baar bola aur maan gaya?','बस इतना? एक बार बोला और मान गया?','shocked@0','talk'),
 L('DAD_M14_011','Woh udhaar nahi leta, isliye uski izzat karta hoon.','वो उधार नहीं लेता, इसलिए उसकी इज़्ज़त करता हूँ।','smug@0 grin@5','talk'),
 L('DAD_M14_012','Ek bhi chonch nahi khaayi? Tu toh murgi se tez nikla!','एक भी चोंच नहीं खाई? तू तो मुर्गी से तेज़ निकला!','shocked@0 laugh@5','laugh'),
 L('SAP_M14_041','Dada, yeh taareef thi ya beizzati?','दादा, ये तारीफ़ थी या बेइज़्ज़ती?','neutral@0 smug@4','talk'),
 L('SAP_MUR_001','Chalo behno, phir se bhaagne ka time ho gaya!','चलो बहनो, फिर से भागने का टाइम हो गया!','grin@0 smug@3','talk'),
],{
 'm14_start':[['DAD_M14_001','SAP_M14_001','DAD_M14_002','DAD_M14_003','SAP_M14_002','DAD_M14_004']],
 **{f'm14_got{i+1}':[[f'SAP_M14_01{i}']] for i in range(5)},
 'm14_flee':[['SAP_M14_020'],['SAP_M14_021']],'m14_daana':[['SAP_M14_022']],'m14_raja':[['SAP_M14_030']],'m14_peck':[['SAP_M14_031'],['SAP_M14_032']],
 'm14_end':[['DAD_M14_010','SAP_M14_040','DAD_M14_011']],'m14_end_good':[['DAD_M14_010','SAP_M14_040','DAD_M14_012','SAP_M14_041']],'murgi_go':[['SAP_MUR_001']],
},rules={**{k:dict(rank='mission') for k in ['m14_raja','m14_peck']+[f'm14_got{i}' for i in range(1,6)]},'m14_daana':dict(rank='ambient',cooldown=12)})
mission('m14_murgi_pakdo','M14','Murgi Pakdo','M13','dada_murgi',160,40,'Chhe murgiyan pakdi. Phir ek murge ne mujhe pakda.',[('hens','Catch the hens','murgi'),('murga','Run to Dada! Raja is angry','murgi_dada')])
json.dump(dict(id='murgi_hunt',title='Murgi Hunt',after='M14',**{'from':''},money=10,bonus=0,game=True,tale='',steps=[dict(id='hens',text='Catch them all',target='murgi')]),open(D+'missions/murgi_hunt.json','w'),ensure_ascii=False,indent='\t')
