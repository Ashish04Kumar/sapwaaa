import json,sys
D='Assets/_Game/Data/dialogue/'
def L(id,text,say,look,gesture=''):
    who={'SHR':'Sheru','SAP':'Sapuwa','DAD':'Chunni Dada'}[id[:3]]
    assert len(text.split())==len(say.split()),(id,len(text.split()),len(say.split()))
    d=dict(who=who,text=text,say=say,look=look.split())
    if gesture: d['gesture']=gesture
    return id,d
def put(name,lines=(),talks=None,rules=None,choices=None,rank=None):
    p=D+name+'.json'
    try: j=json.load(open(p))
    except FileNotFoundError: j={'lines':{},'talks':{}}
    j['lines'].update(dict(lines)); j['talks'].update(talks or {})
    if rank: j['rank']=rank
    if rules: j.setdefault('rules',{}).update(rules)
    if choices: j.setdefault('choices',{}).update(choices)
    json.dump(j,open(p,'w'),ensure_ascii=False,indent='\t'); open(p,'a').write('\n')
def O(label,then): return dict(label=label,then=then)
sh=json.load(open(D+'sheru.json'))['talks']
base=lambda t:[v for v in t if not v[-1].startswith('?')]
put('sheru',[
 L('SHR_ASK_001','Beta, sach bata. Aaj baal kaise lag rahe hain?','बेटा, सच बता। आज बाल कैसे लग रहे हैं?','peer@0 smug@3','hair'),
 L('SAP_ASK_001','Ekdum hero! Shampoo wale bhi sharma jaayein.','एकदम हीरो! शैम्पू वाले भी शर्मा जाएँ।','grin@0 smug@2','talk'),
 L('SHR_ASK_002','Dekha? Sach bolne wale ab bhi zinda hain.','देखा? सच बोलने वाले अब भी ज़िंदा हैं।','grin@0 smug@1','yes'),
 L('SAP_ASK_002','Jhaadu jaise. Aangan saaf kar dein kya?','झाड़ू जैसे। आँगन साफ़ कर दें क्या?','neutral@0 laugh@2','talk'),
 L('SHR_ASK_003','Jhaadu? Yeh imported jhaadu hai, beta!','झाड़ू? ये इम्पोर्टेड झाड़ू है, बेटा!','shocked@0 smug@2','no'),
 L('SAP_ASK_003','Baal? Maine socha koi billi so rahi hai.','बाल? मैंने सोचा कोई बिल्ली सो रही है।','shocked@0 laugh@4','talk'),
 L('SHR_ASK_004','Billi? Sher ke sar pe billi?','बिल्ली? शेर के सर पे बिल्ली?','angry@0 scared@4','no'),
 L('SHR_ASK_010','Dost, shaam ka kya plan hai?','दोस्त, शाम का क्या प्लान है?','grin@0','talk'),
 L('SAP_ASK_010','Phir se race! Is baar baal baandh ke aana.','फिर से रेस! इस बार बाल बाँध के आना।','grin@0 smug@3','talk'),
 L('SHR_ASK_011','Race? Achanak mere pair mein dard hai.','रेस? अचानक मेरे पैर में दर्द है।','scared@0 sad@2','no'),
 L('SAP_ASK_011','Chai pe charcha. Paise tu dega.','चाय पे चर्चा। पैसे तू देगा।','smug@0 grin@3','talk'),
 L('SHR_ASK_012','Charcha meri, chai teri. Barabar ka hisaab!','चर्चा मेरी, चाय तेरी। बराबर का हिसाब!','smug@0 grin@4','talk'),
 L('SAP_ASK_012','Bholu ke saath Ludo khelte hain!','भोलू के साथ लूडो खेलते हैं!','grin@0','talk'),
 L('SHR_ASK_013','Nahi beta! Woh haar ke seeng dikhata hai.','नहीं बेटा! वो हार के सींग दिखाता है।','scared@0 peer@4','no'),
],{
 'sheru':base(sh['sheru'])+[['SHR_ASK_001','?sheru_baal']], 'sheru_friend':base(sh['sheru_friend'])+[['SHR_ASK_010','?sheru_shaam']],
 'sheru_baal_hero':[['SAP_ASK_001','SHR_ASK_002']],'sheru_baal_jhaadu':[['SAP_ASK_002','SHR_ASK_003']],'sheru_baal_billi':[['SAP_ASK_003','SHR_ASK_004']],
 'sheru_shaam_race':[['SAP_ASK_010','SHR_ASK_011']],'sheru_shaam_chai':[['SAP_ASK_011','SHR_ASK_012']],'sheru_shaam_ludo':[['SAP_ASK_012','SHR_ASK_013']],
},choices={
 'sheru_baal':[O('Ekdum hero!','sheru_baal_hero'),O('Jhaadu jaise...','sheru_baal_jhaadu'),O('Kaunse baal?','sheru_baal_billi')],
 'sheru_shaam':[O('Phir se race!','sheru_shaam_race'),O('Chai pe charcha','sheru_shaam_chai'),O('Bholu ke saath Ludo','sheru_shaam_ludo')]})
put('shop',[
 L('DAD_PAH_001','Paheli sun! Do seeng, chaar taang, aur akal zero. Kaun?','पहेली सुन! दो सींग, चार टाँग, और अक़्ल ज़ीरो। कौन?','grin@0 smug@6','talk'),
 L('DAD_PAH_002','Jitna sukhaata hai, utna khud bheegta hai. Kya?','जितना सुखाता है, उतना ख़ुद भीगता है। क्या?','smug@0 grin@7','talk'),
 L('DAD_PAH_003','Sab khaate hain, par pet kisi ka nahi bharta!','सब खाते हैं, पर पेट किसी का नहीं भरता!','smug@0 grin@6','talk'),
 L('SAP_PAH_011','Bholu! Par dheere bolo, sun lega.','भोलू! पर धीरे बोलो, सुन लेगा।','grin@0 scared@3'),
 L('SAP_PAH_012','Sheru Bhai! Seeng baalon mein chhupe hain.','शेरू भाई! सींग बालों में छुपे हैं।','smug@0 laugh@3'),
 L('SAP_PAH_013','Aapka purana scooter, Dada!','आपका पुराना स्कूटर, दादा!','smug@0 grin@2'),
 L('SAP_PAH_021','Tauliya! Roz nahata hoon main, Dada.','तौलिया! रोज़ नहाता हूँ मैं, दादा।','grin@0 smug@2'),
 L('SAP_PAH_022','Sheru ke baal! Teen ghante lagte hain.','शेरू के बाल! तीन घंटे लगते हैं।','smug@0 laugh@3'),
 L('SAP_PAH_023','Meri kismat! Hamesha paani phir jaata hai.','मेरी क़िस्मत! हमेशा पानी फिर जाता है।','sad@0 smug@4'),
 L('SAP_PAH_031','Kasam! Main toh roz khaata hoon.','क़सम! मैं तो रोज़ खाता हूँ।','grin@0 smug@2'),
 L('SAP_PAH_032','Aapka paan! Jeb zaroor khaali hoti hai.','आपका पान! जेब ज़रूर ख़ाली होती है।','smug@0 grin@3'),
 L('SAP_PAH_033','Chai! Isliye toh doosri maangta hoon.','चाय! इसलिए तो दूसरी माँगता हूँ।','grin@0'),
 L('DAD_PAH_010','Sahi jawab! Is baar chai mere khaate mein.','सही जवाब! इस बार चाय मेरे खाते में।','grin@0','laugh'),
 L('DAD_PAH_011','Arre waah! Chai ke saath akal bhi garam hai.','अरे वाह! चाय के साथ अक़्ल भी गरम है।','grin@0','laugh'),
 L('DAD_PAH_020','Galat! Akal bhi udhaar pe chahiye kya?','ग़लत! अक़्ल भी उधार पे चाहिए क्या?','smug@0 grin@4','talk'),
 L('DAD_PAH_021','Galat beta! Par hansa diya, maaf kiya.','ग़लत बेटा! पर हँसा दिया, माफ़ किया।','smug@0 laugh@3','laugh'),
],{
 'dada_paheli':[['DAD_PAH_001','?paheli_bholu'],['DAD_PAH_002','?paheli_tauliya'],['DAD_PAH_003','?paheli_kasam']],
 'paheli_sahi_bholu':[['SAP_PAH_011','DAD_PAH_010']],'paheli_sahi_tauliya':[['SAP_PAH_021','DAD_PAH_011']],'paheli_sahi_kasam':[['SAP_PAH_031','DAD_PAH_010']],
 'paheli_sheru':[['SAP_PAH_012','DAD_PAH_021']],'paheli_scooter':[['SAP_PAH_013','DAD_PAH_020']],
 'paheli_baal':[['SAP_PAH_022','DAD_PAH_021']],'paheli_kismat':[['SAP_PAH_023','DAD_PAH_020']],
 'paheli_paan':[['SAP_PAH_032','DAD_PAH_021']],'paheli_chai':[['SAP_PAH_033','DAD_PAH_020']],
},{'shop_call':dict(rank='ambient',cooldown=60),'shop_bye':dict(rank='ambient')},{
 'paheli_bholu':[O('Sheru Bhai!','paheli_sheru'),O('Bholu!','paheli_sahi_bholu'),O('Aapka scooter!','paheli_scooter')],
 'paheli_tauliya':[O('Tauliya!','paheli_sahi_tauliya'),O('Sheru ke baal!','paheli_baal'),O('Meri kismat!','paheli_kismat')],
 'paheli_kasam':[O('Aapka paan!','paheli_paan'),O('Chai!','paheli_chai'),O('Kasam!','paheli_sahi_kasam')]})
put('chatter',[
 L('SAP_IDL_001','Itni shaanti? Zaroor kuch gadbad hai.','इतनी शांति? ज़रूर कुछ गड़बड़ है।','smug@0 scared@2'),
 L('SAP_IDL_002','Khade khade toh main statue ban jaunga.','खड़े खड़े तो मैं स्टैच्यू बन जाऊँगा।','sad@0 smug@4'),
 L('SAP_IDL_003','Koi dekh raha hai kya? Thoda style maar loon.','कोई देख रहा है क्या? थोड़ा स्टाइल मार लूँ।','smug@0 grin@5'),
 L('SAP_IDL_004','Hawa achhi hai. Kaam hi bura hai.','हवा अच्छी है। काम ही बुरा है।','grin@0 sad@3'),
 L('SAP_DRV_001','Seat belt? Auto mein toh himmat baandhte hain.','सीट बेल्ट? ऑटो में तो हिम्मत बाँधते हैं।','smug@0 grin@4'),
 L('SAP_DRV_002','Chalo! Gaon ki Formula One shuru.','चलो! गाँव की फ़ॉर्मूला वन शुरू।','grin@0'),
 L('SAP_DRV_003','Meter kharab hai, par dil saaf hai.','मीटर ख़राब है, पर दिल साफ़ है।','smug@0 grin@4'),
 L('SAP_CRS_001','Arre! Deewar khud saamne aa gayi!','अरे! दीवार ख़ुद सामने आ गई!','shocked@0 angry@2'),
 L('SAP_CRS_002','Gaadi ne bas halka sa pyaar kiya.','गाड़ी ने बस हल्का सा प्यार किया।','scared@0 smug@3'),
 L('SAP_CRS_003','Kisi ne dekha toh nahi na?','किसी ने देखा तो नहीं ना?','scared@0'),
 L('SAP_FND_001','Paani ki tanki! Upar se dialogue maarne ka mann hai.','पानी की टंकी! ऊपर से डायलॉग मारने का मन है।','shocked@0 grin@3'),
 L('SAP_FND_002','Haat lag gaya! Jeb khaali, aankhein bhari.','हाट लग गया! जेब ख़ाली, आँखें भरी।','grin@0 sad@3'),
],{
 'idle':[['SAP_IDL_001'],['SAP_IDL_002'],['SAP_IDL_003'],['SAP_IDL_004']],'drive':[['SAP_DRV_001'],['SAP_DRV_002'],['SAP_DRV_003']],
 'crash':[['SAP_CRS_001'],['SAP_CRS_002'],['SAP_CRS_003']],'found_tank':[['SAP_FND_001']],'found_haat':[['SAP_FND_002']],
},{'idle':dict(cooldown=45),'drive':dict(cooldown=60),'crash':dict(cooldown=15)},rank='ambient')
A=dict(rank='ambient')
put('ludo',rules={k:A for k in ('ludo_six','ludo_cut','ludo_was_cut','ludo_home','ludo_three')})
for f in ('m01_bholu_ki_pyaas','m02_matka_express','m04_sher_ki_race','m05_chashma_gayab','m06_vip_savaari','m07_matka_phod','m08_bazaar_mein_bholu'):
    put(f,rank='mission',rules={'m02_matka_express':{'m02_broken':dict(patience=3)},'m04_sher_ki_race':{'m04_hair':A,'m04_dada':A},'m06_vip_savaari':{'m06_wind':A,'m06_knock':A,'m06_left':dict(patience=3)},'m08_bazaar_mein_bholu':{'m08_run':dict(rank='ambient',patience=4)}}.get(f))
