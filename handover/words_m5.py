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
put('m09_udhaar_ki_diary',[
 L('DAD_M09_001','Beta, pakad! Meri udhaar ki diary hawa mein udd gayi!','बेटा, पकड़! मेरी उधार की डायरी हवा में उड़ गई!','scared@0','talk'),
 L('SAP_M09_001','Udhaar band hai bolte ho, aur diary bhi rakhte ho?','उधार बंद है बोलते हो, और डायरी भी रखते हो?','peer@0 smug@5'.replace('peer','neutral'),'talk'),
 L('DAD_M09_002','Naya udhaar band hai. Purana toh khazaana hai!','नया उधार बंद है। पुराना तो ख़ज़ाना है!','smug@0 grin@4','talk'),
 L('SAP_M09_002','Khazaana pakadna mera shauk hai. Kitne panne?','ख़ज़ाना पकड़ना मेरा शौक़ है। कितने पन्ने?','grin@0 smug@5'),
 L('DAD_M09_003','Aath panne! Jiska panna gaya, uska udhaar maaf.','आठ पन्ने! जिसका पन्ना गया, उसका उधार माफ़।','scared@0 sad@3','talk'),
 L('SAP_M09_010','Pakda! Likha hai: Masterji, do paan, teen saal.','पकड़ा! लिखा है: मास्टरजी, दो पान, तीन साल।','grin@0 shocked@6'),
 L('SAP_M09_011','Bholu, chaar kilo bhindi. Khur ka nishaan bhi hai!','भोलू, चार किलो भिंडी। खुर का निशान भी है!','neutral@0 laugh@4'),
 L('SAP_M09_012','Sarpanch Amma, ek loudspeaker. Wajah: pehla wala phat gaya.','सरपंच अम्मा, एक लाउडस्पीकर। वजह: पहला वाला फट गया।','neutral@0 grin@5'),
 L('SAP_M09_013','Yeh mera naam hai! Yeh panna hawa mein hi theek tha.','ये मेरा नाम है! ये पन्ना हवा में ही ठीक था।','shocked@0 sad@4'),
 L('SAP_M09_014','Sheru Bhai, teen sau barah chai. Teen sau barah!','शेरू भाई, तीन सौ बारह चाय। तीन सौ बारह!','neutral@0 shocked@6'),
 L('SAP_M09_015','Sheru Bhai, ek kanghi. Phir ek aur kanghi.','शेरू भाई, एक कंघी। फिर एक और कंघी।','neutral@0 smug@4'),
 L('SAP_M09_016','Phir se Sheru Bhai? Yeh diary hai ya uski kahani?','फिर से शेरू भाई? ये डायरी है या उसकी कहानी?','shocked@0 laugh@4'),
 L('SAP_M09_017','Aakhri panna! Hisaab poora, saans adhoori.','आख़िरी पन्ना! हिसाब पूरा, साँस अधूरी।','grin@0 sad@4'),
 L('SAP_M09_020','Arre! Kaagaz ke bhi pair lag gaye?','अरे! काग़ज़ के भी पैर लग गए?','shocked@0'),
 L('SAP_M09_021','Ruk ja, kaagaz! Main shareef aadmi hoon.','रुक जा, काग़ज़! मैं शरीफ़ आदमी हूँ।','angry@0 smug@3'),
 L('SHR_M09_001','Beta! Suna hai mera naam kuch pannon mein hai?','बेटा! सुना है मेरा नाम कुछ पन्नों में है?','grin@0 peer@3','talk'),
 L('SAP_M09_030','Kuch? Teen sau barah chai, Sheru Bhai!','कुछ? तीन सौ बारह चाय, शेरू भाई!','smug@0 laugh@1','talk'),
 L('SHR_M09_002','Dheere bol! Yeh le pachaas. Panne mujhe de de.','धीरे बोल! ये ले पचास। पन्ने मुझे दे दे।','scared@0 smug@2','talk'),
 L('SAP_M09_031','Pachaas? Lao! Kitni tez hawa hai na aaj.','पचास? लाओ! कितनी तेज़ हवा है ना आज।','grin@0 smug@2','talk'),
 L('SHR_M09_003','Samajhdaar ladka! Saari galti hawa ki hai.','समझदार लड़का! सारी ग़लती हवा की है।','grin@0 smug@2','yes'),
 L('SAP_M09_032','Nahi! Dada ki chai imaandaari se banti hai.','नहीं! दादा की चाय ईमानदारी से बनती है।','angry@0 smug@4','no'),
 L('SHR_M09_004','Aur meri izzat? Woh kis se banti hai?','और मेरी इज़्ज़त? वो किस से बनती है?','sad@0','no'),
 L('SAP_M09_033','Sau do, tab sochta hoon.','सौ दो, तब सोचता हूँ।','smug@0','talk'),
 L('SHR_M09_005','Sau? Itne mein toh naye baal aa jaate hain!','सौ? इतने में तो नए बाल आ जाते हैं!','shocked@0 sad@3','no'),
 L('SAP_M09_040','Dada, poore aath panne. Ek bhi kam nahi.','दादा, पूरे आठ पन्ने। एक भी कम नहीं।','grin@0','talk'),
 L('DAD_M09_010','Waah beta! Imaandaar aadmi, aur mere gaon mein?','वाह बेटा! ईमानदार आदमी, और मेरे गाँव में?','grin@0','laugh'),
 L('DAD_M09_011','Yeh le, mera purana gamchha. Shaan se pehenna.','ये ले, मेरा पुराना गमछा। शान से पहनना।','smug@0 grin@5','give'),
 L('SAP_M09_041','Dada, paanch panne mile. Baaki hawa kha gayi.','दादा, पाँच पन्ने मिले। बाक़ी हवा खा गई।','neutral@0 smug@4','talk'),
 L('DAD_M09_012','Hawa ke baal safed the kya? Suit bhi pehna tha?','हवा के बाल सफ़ेद थे क्या? सूट भी पहना था?','smug@0 laugh@6','talk'),
 L('SAP_M09_042','Dada, aap sab jaante ho na?','दादा, आप सब जानते हो ना?','scared@0','talk'),
 L('DAD_M09_013','Sattar saal ka hoon, beta. Chuna lagana mera kaam hai!','सत्तर साल का हूँ, बेटा। चूना लगाना मेरा काम है!','smug@0 grin@5','laugh'),
],{
 'm09_start':[['DAD_M09_001','SAP_M09_001','DAD_M09_002','SAP_M09_002','DAD_M09_003']],
 **{f'm09_page{i+1}':[[f'SAP_M09_01{i}']] for i in range(8)},'m09_flee':[['SAP_M09_020'],['SAP_M09_021']],
 'm09_sheru':[['SHR_M09_001','SAP_M09_030','SHR_M09_002','?m09_panne']],
 'm09_sauda':[['SAP_M09_031','SHR_M09_003']],'m09_sach':[['SAP_M09_032','SHR_M09_004']],'m09_sau':[['SAP_M09_033','SHR_M09_005']],
 'm09_end_sach':[['SAP_M09_040','DAD_M09_010','DAD_M09_011']],'m09_end_sauda':[['SAP_M09_041','DAD_M09_012','SAP_M09_042','DAD_M09_013']],
},{'m09_panne':[O('Pachaas mein sauda!','m09_sauda'),O('Dada ko sach bolunga','m09_sach'),O('Sau do!','m09_sau')]},
 {'m09_flee':dict(rank='ambient',cooldown=12)},'mission')
put('m10_laddoo_express',[
 L('AMA_M10_001','Suno suno suno! Main Sarpanch Amma bol rahi hoon!','सुनो सुनो सुनो! मैं सरपंच अम्मा बोल रही हूँ!'),
 L('SAP_M10_001','Amma, main yahin khada hoon. Dheere bolo!','अम्मा, मैं यहीं खड़ा हूँ। धीरे बोलो!','scared@0 sad@5','talk'),
 L('AMA_M10_002','Loudspeaker ka paisa wasool karna hai! Mele ke laddoo laane hain.','लाउडस्पीकर का पैसा वसूल करना है! मेले के लड्डू लाने हैं।'),
 L('SAP_M10_002','Laddoo? Yeh kaam toh main muft mein bhi kar doon.','लड्डू? ये काम तो मैं मुफ़्त में भी कर दूँ।','grin@0 smug@6','talk'),
 L('AMA_M10_003','Yaad rakhna, poore pachaas hain! Aur raste mein Bholu hai.','याद रखना, पूरे पचास हैं! और रास्ते में भोलू है।'),
 L('AMA_M10_004','Suno suno! Naye laddoo ban gaye. Is baar bachaana!','सुनो सुनो! नए लड्डू बन गए। इस बार बचाना!'),
 L('SAP_M10_010','Pachaas laddoo! Khushboo se hi pet bhar gaya.','पचास लड्डू! ख़ुशबू से ही पेट भर गया।','grin@0'),
 L('SAP_M10_011','Ek minute! Peeche yeh dhak dhak kaisi hai?','एक मिनट! पीछे ये धक धक कैसी है?','shocked@0 scared@3'),
 L('SAP_M10_020','Bholu! Yeh mele ke laddoo hain, tere nahi!','भोलू! ये मेले के लड्डू हैं, तेरे नहीं!','angry@0'),
 L('SAP_M10_021','Bhaag auto, bhaag! Peeche bhookha bail hai!','भाग ऑटो, भाग! पीछे भूखा बैल है!','scared@0'),
 L('SAP_M10_022','Itni speed toh isne khet mein nahi dikhayi!','इतनी स्पीड तो इसने खेत में नहीं दिखाई!','shocked@0'),
 L('SAP_M10_025','Arre! Do laddoo ek saath kha gaya!','अरे! दो लड्डू एक साथ खा गया!','shocked@0'),
 L('SAP_M10_026','Kam kha, Bholu! Mooh meetha, pet mota!','कम खा, भोलू! मुँह मीठा, पेट मोटा!','angry@0 smug@3'),
 L('SAP_M10_030','Sab kha gaya! Dabba bhi chaat gaya.','सब खा गया! डब्बा भी चाट गया।','sad@0 shocked@3'),
 L('AMA_M10_010','Suno suno! Mele ke laddoo ab Bholu ke pet mein hain!','सुनो सुनो! मेले के लड्डू अब भोलू के पेट में हैं!'),
 L('AMA_M10_020','Suno suno! Laddoo aa gaye! Ginti chaalu hai.','सुनो सुनो! लड्डू आ गए! गिनती चालू है।'),
 L('SAP_M10_040','Kam lagein toh samajhna hawa kha gayi, Amma.','कम लगें तो समझना हवा खा गई, अम्मा।','smug@0 grin@5','talk'),
 L('AMA_M10_021','Hawa ke seeng nahi hote! Chalo, mele ka mooh meetha hua.','हवा के सींग नहीं होते! चलो, मेले का मुँह मीठा हुआ।'),
 L('AMA_M10_022','Ginti poori hai? Is gaon mein chamatkaar hote hain!','गिनती पूरी है? इस गाँव में चमत्कार होते हैं!'),
 L('SAP_M10_041','Ek bhi nahi khaya. Bas soongha hai, kasam se.','एक भी नहीं खाया। बस सूँघा है, क़सम से।','grin@0 smug@4','talk'),
 L('BHO_M10_001','HMMPHHH!',sound='bull_long'),
],{
 'm10_start':[['AMA_M10_001','SAP_M10_001','AMA_M10_002','SAP_M10_002','AMA_M10_003']],'m10_again':[['AMA_M10_004']],
 'm10_load':[['SAP_M10_010']],'m10_behind':[['BHO_M10_001','SAP_M10_011']],'m10_chase':[['SAP_M10_020'],['SAP_M10_021'],['SAP_M10_022']],
 'm10_bite':[['SAP_M10_025'],['SAP_M10_026']],'m10_lost':[['SAP_M10_030','AMA_M10_010']],
 'm10_end':[['AMA_M10_020','SAP_M10_040','AMA_M10_021']],'m10_good':[['AMA_M10_020','AMA_M10_022','SAP_M10_041']],
},None,{'m10_chase':dict(rank='ambient',cooldown=7),'m10_bite':dict(rank='ambient',cooldown=5)},'mission')
put('m11_chanda_chor_kaun',[
 L('AMA_M11_001','Suno suno! Mele ka chanda gayab! Poora dabba gayab!','सुनो सुनो! मेले का चंदा ग़ायब! पूरा डब्बा ग़ायब!'),
 L('SAP_M11_001','Mujhe mat dekho. Meri jeb mein sirf chhed hai.','मुझे मत देखो। मेरी जेब में सिर्फ़ छेद है।','scared@0 sad@3','no'),
 L('AMA_M11_002','Toh chor dhoondh! Aaj se tu Inspector Sapuwa hai.','तो चोर ढूँढ! आज से तू इंस्पेक्टर सपुवा है।'),
 L('SAP_M11_002','Inspector Sapuwa! Naam mein hi khauf hai.','इंस्पेक्टर सपुवा! नाम में ही ख़ौफ़ है।','smug@0 grin@4','fold_arms'),
 L('SAP_M11_010','Zameen chipchipi hai. Chor ke haath meethe the?','ज़मीन चिपचिपी है। चोर के हाथ मीठे थे?','neutral@0 shocked@3'),
 L('SAP_M11_011','Aur yeh gol nishaan... joota toh nahi lagta.','और ये गोल निशान... जूता तो नहीं लगता।','neutral@0 smug@4'),
 L('SAP_M11_020','Sheru Bhai, kal raat kahan the? Sach bolna!','शेरू भाई, कल रात कहाँ थे? सच बोलना!','angry@0 smug@6','talk'),
 L('SHR_M11_001','Baal set kar raha tha. Gawah chahiye? Aaina hai!','बाल सेट कर रहा था। गवाह चाहिए? आईना है!','smug@0 grin@7','hair'),
 L('SAP_M11_021','Aur chanda? Kitna diya tha?','और चंदा? कितना दिया था?','smug@0','talk'),
 L('SHR_M11_002','Poora ek rupaya! Raseed aaj tak nahi mili.','पूरा एक रुपया! रसीद आज तक नहीं मिली।','grin@0 angry@3','talk'),
 L('SAP_M11_030','Dada, dabba aakhri baar kisne band kiya?','दादा, डब्बा आख़िरी बार किसने बंद किया?','neutral@0 smug@4','talk'),
 L('DAD_M11_001','Maine, beta. Gond khatam tha, toh gud laga diya.','मैंने, बेटा। गोंद ख़त्म था, तो गुड़ लगा दिया।','smug@0 grin@6','talk'),
 L('SAP_M11_031','Gud? Matlab dabba chaatne layak tha!','गुड़? मतलब डब्बा चाटने लायक़ था!','shocked@0 grin@1','talk'),
 L('DAD_M11_002','Itna meetha ki main khud do baar chaat gaya.','इतना मीठा कि मैं ख़ुद दो बार चाट गया।','smug@0 laugh@4','laugh'),
 L('AMA_M11_010','Bol, Inspector! Chor kaun hai?','बोल, इंस्पेक्टर! चोर कौन है?'),
 L('SAP_M11_040','Sheru Bhai! Dabba baalon mein chhupaya hai.','शेरू भाई! डब्बा बालों में छुपाया है।','angry@0 smug@3','talk'),
 L('AMA_M11_011','Uske baalon mein kanghi nahi jaati, dabba kaise jayega?','उसके बालों में कंघी नहीं जाती, डब्बा कैसे जाएगा?'),
 L('SAP_M11_041','Chunni Dada! Unke haath gud se meethe the.','चुन्नी दादा! उनके हाथ गुड़ से मीठे थे।','smug@0','talk'),
 L('AMA_M11_012','Jo udhaar nahi deta, woh chori kya karega?','जो उधार नहीं देता, वो चोरी क्या करेगा?'),
 L('AMA_M11_013','Galat! Das rupaye kate. Phir se soch!','ग़लत! दस रुपए कटे। फिर से सोच!'),
 L('SAP_M11_042','Bholu! Meetha dabba, gol nishaan, bada pet!','भोलू! मीठा डब्बा, गोल निशान, बड़ा पेट!','smug@0 grin@3','talk'),
 L('AMA_M11_014','Gaon ka bail? Jaa, ghaas ke dher mein dekh!','गाँव का बैल? जा, घास के ढेर में देख!'),
 L('SAP_M11_050','Mil gaya! Chaata hua hai, par paise poore hain.','मिल गया! चाटा हुआ है, पर पैसे पूरे हैं।','grin@0 shocked@2'),
 L('SAP_M11_051','Bholu chor nahi hai. Bas meethe ka premi hai.','भोलू चोर नहीं है। बस मीठे का प्रेमी है।','smug@0 laugh@4'),
 L('AMA_M11_020','Suno suno! Inspector Sapuwa ne case suljha diya!','सुनो सुनो! इंस्पेक्टर सपुवा ने केस सुलझा दिया!'),
 L('SAP_M11_060','Dabba thoda geela hai, Amma. Sawaal mat poochna.','डब्बा थोड़ा गीला है, अम्मा। सवाल मत पूछना।','smug@0 scared@5','talk'),
 L('AMA_M11_021','Kal mela hai! Naha ke aana, Inspector.','कल मेला है! नहा के आना, इंस्पेक्टर।'),
],{
 'm11_start':[['AMA_M11_001','SAP_M11_001','AMA_M11_002','SAP_M11_002']],'m11_haat':[['SAP_M11_010','SAP_M11_011']],
 'm11_sheru':[['SAP_M11_020','SHR_M11_001','SAP_M11_021','SHR_M11_002']],'m11_dada':[['SAP_M11_030','DAD_M11_001','SAP_M11_031','DAD_M11_002']],
 'm11_kaun':[['AMA_M11_010','?m11_chor']],'m11_galat_sheru':[['SAP_M11_040','AMA_M11_011','AMA_M11_013','?m11_chor']],'m11_galat_dada':[['SAP_M11_041','AMA_M11_012','AMA_M11_013','?m11_chor']],
 'm11_sahi':[['SAP_M11_042','AMA_M11_014']],'m11_hay':[['SAP_M11_050','SAP_M11_051']],'m11_end':[['AMA_M11_020','SAP_M11_060','AMA_M11_021']],
},{'m11_chor':[O('Sheru Bhai','m11_galat_sheru'),O('Chunni Dada','m11_galat_dada'),O('Bholu','m11_sahi')]},None,'mission')
put('m12_gaon_ka_mela',[
 L('AMA_M12_001','Suno suno! Aaj mela hai, aur mukhya atithi gayab!','सुनो सुनो! आज मेला है, और मुख्य अतिथि ग़ायब!'),
 L('SAP_M12_001','Woh safed suit wala? Shaayad baal sukha raha hai.','वो सफ़ेद सूट वाला? शायद बाल सुखा रहा है।','smug@0 grin@4','talk'),
 L('AMA_M12_002','Dhoondh ke la! Nahi toh bhaashan tu dega!','ढूँढ के ला! नहीं तो भाषण तू देगा!'),
 L('AMA_M12_003','Suno suno! Phir se koshish. Mela tere bharose hai!','सुनो सुनो! फिर से कोशिश। मेला तेरे भरोसे है!'),
 L('SAP_M12_010','Sheru Bhai! Poora gaon wait kar raha hai.','शेरू भाई! पूरा गाँव वेट कर रहा है।','shocked@0 angry@4','talk'),
 L('SHR_M12_001','Beta... mujhe bhaashan se darr lagta hai.','बेटा... मुझे भाषण से डर लगता है।','scared@0 sad@3','talk'),
 L('SAP_M12_011','Tumhe? Sher ko?','तुम्हें? शेर को?','shocked@0','talk'),
 L('SHR_M12_002','Sher jungle ka hota hai. Stage ka nahi!','शेर जंगल का होता है। स्टेज का नहीं!','sad@0 scared@5','no'),
 L('SAP_M12_012','Main saath khada rahunga. Dost kis liye hote hain?','मैं साथ खड़ा रहूँगा। दोस्त किस लिए होते हैं?','grin@0','talk'),
 L('SHR_M12_003','Dost... theek hai. Par tu aage khada rehna!','दोस्त... ठीक है। पर तू आगे खड़ा रहना!','sad@0 grin@3','yes'),
 L('SAP_M12_013','Aaj baal zabardast lag rahe hain, Sheru Bhai.','आज बाल ज़बरदस्त लग रहे हैं, शेरू भाई।','smug@0 grin@2','talk'),
 L('SHR_M12_004','Sach? Toh duniya ko kyun tarsaayein? Chalo!','सच? तो दुनिया को क्यों तरसाएँ? चलो!','peer@0 smug@1','hair'),
 L('SAP_M12_014','Pachaas laddoo hain. Bhaashan ke baad ek tumhara.','पचास लड्डू हैं। भाषण के बाद एक तुम्हारा।','grin@0 smug@3','talk'),
 L('SHR_M12_005','Do! Aur kisi ko batana mat.','दो! और किसी को बताना मत।','peer@0 smug@1','talk'),
 L('SHR_M12_010','Jaldi chala! Nahi, dheere! Nahi, jaldi!','जल्दी चला! नहीं, धीरे! नहीं, जल्दी!','scared@0','talk'),
 L('AMA_M12_005','Suno suno! Bas thoda sa time bacha hai!','सुनो सुनो! बस थोड़ा सा टाइम बचा है!'),
 L('SHR_M12_011','Der ho gayi. Chalo, agle saal aate hain!','देर हो गई। चलो, अगले साल आते हैं!','sad@0 grin@3','talk'),
 L('AMA_M12_010','Suno suno suno! Gaon ka mela shuru hota hai!','सुनो सुनो सुनो! गाँव का मेला शुरू होता है!'),
 L('SHR_M12_020','Bhaiyo aur... aur... beta, main bhool gaya!','भाइयो और... और... बेटा, मैं भूल गया!','smug@0 scared@2','talk'),
 L('SAP_M12_020','Is gaon ki chai mein cheeni kam, pyaar zyada hai!','इस गाँव की चाय में चीनी कम, प्यार ज़्यादा है!','grin@0','talk'),
 L('DAD_M12_001','Waah! Cheeni mehengi hai, beta. Pyaar muft hai!','वाह! चीनी महँगी है, बेटा। प्यार मुफ़्त है!','grin@0','laugh'),
 L('SAP_M12_021','Yahan udhaar band hai, par dosti chaalu hai!','यहाँ उधार बंद है, पर दोस्ती चालू है!','smug@0 grin@4','talk'),
 L('DAD_M12_002','Kya baat hai! Yeh board pe likhwaunga.','क्या बात है! ये बोर्ड पे लिखवाऊँगा।','grin@0','laugh'),
 L('SAP_M12_022','Main gareeb hoon, par mera style ameer hai!','मैं ग़रीब हूँ, पर मेरा स्टाइल अमीर है!','smug@0','talk'),
 L('SHR_M12_021','Arre! Yeh line toh meri thi!','अरे! ये लाइन तो मेरी थी!','shocked@0 angry@1','no'),
 L('SHR_M12_022','Achha chal raha hai! Ab kuch dil se bol.','अच्छा चल रहा है! अब कुछ दिल से बोल।','grin@0 peer@4','talk'),
 L('SAP_M12_030','Taali Bholu ke liye! Chor nahi, dil ka raja hai.','ताली भोलू के लिए! चोर नहीं, दिल का राजा है।','grin@0','talk'),
 L('BHO_M12_001','HMMMPH!',sound='bull_long'),
 L('SAP_M12_031','Taali Dada ke liye! Inki chai se gaon jaagta hai.','ताली दादा के लिए! इनकी चाय से गाँव जागता है।','grin@0','talk'),
 L('DAD_M12_003','Bas kar, beta. Aankh mein dhuaan chala gaya.','बस कर, बेटा। आँख में धुआँ चला गया।','sad@0 grin@3','talk'),
 L('SAP_M12_032','Taali Sheru Bhai ke liye! Inke bina gaon chupchaap tha.','ताली शेरू भाई के लिए! इनके बिना गाँव चुपचाप था।','grin@0','talk'),
 L('SHR_M12_023','Main ro nahi raha. Aankh mein gel gaya hai.','मैं रो नहीं रहा। आँख में जेल गया है।','sad@0 smug@4','no'),
 L('AMA_M12_020','Aur is saal ka Gaon Ka Hero hai...','और इस साल का गाँव का हीरो है...'),
 L('SAP_M12_040','Main taiyaar hoon. Photo left side se lena.','मैं तैयार हूँ। फ़ोटो लेफ़्ट साइड से लेना।','smug@0 grin@3','fold_arms'),
 L('AMA_M12_021','Bholu! Chanda sambhala, aur laddoo bhi test kiye!','भोलू! चंदा सँभाला, और लड्डू भी टेस्ट किए!'),
 L('SAP_M12_041','BHOLU? Usne hi toh sab khaaya tha!','भोलू? उसने ही तो सब खाया था!','shocked@0 angry@1','no'),
 L('SHR_M12_030','Beta, asli hero woh hai jo doosron ko hero banaye.','बेटा, असली हीरो वो है जो दूसरों को हीरो बनाए।','smug@0 grin@6','talk'),
 L('DAD_M12_010','Aur jisne sabko joda, uske liye yeh maala.','और जिसने सबको जोड़ा, उसके लिए ये माला।','grin@0','give'),
 L('SAP_M12_042','Mere liye? Main ro nahi raha. Aankh mein gel gaya hai.','मेरे लिए? मैं रो नहीं रहा। आँख में जेल गया है।','shocked@0 sad@2 grin@6','talk'),
 L('AMA_M12_022','Suno suno! Ab naacho! Aur udhaar abhi bhi band hai!','सुनो सुनो! अब नाचो! और उधार अभी भी बंद है!'),
],{
 'm12_start':[['AMA_M12_001','SAP_M12_001','AMA_M12_002']],'m12_again':[['AMA_M12_003']],
 'm12_find':[['SAP_M12_010','SHR_M12_001','SAP_M12_011','SHR_M12_002','?m12_himmat']],
 'm12_saath':[['SAP_M12_012','SHR_M12_003']],'m12_baal':[['SAP_M12_013','SHR_M12_004']],'m12_laddoo':[['SAP_M12_014','SHR_M12_005']],
 'm12_drive':[['SHR_M12_010']],'m12_hurry':[['AMA_M12_005']],'m12_late':[['SHR_M12_011']],
 'm12_stage':[['AMA_M12_010','SHR_M12_020','?m12_bhaashan']],
 'm12_chai':[['SAP_M12_020','DAD_M12_001','SHR_M12_022','?m12_dil']],'m12_dosti':[['SAP_M12_021','DAD_M12_002','SHR_M12_022','?m12_dil']],'m12_style':[['SAP_M12_022','SHR_M12_021','SHR_M12_022','?m12_dil']],
 'm12_dil_bholu':[['SAP_M12_030','BHO_M12_001']],'m12_dil_dada':[['SAP_M12_031','DAD_M12_003']],'m12_dil_sheru':[['SAP_M12_032','SHR_M12_023']],
 'm12_hero':[['AMA_M12_020','SAP_M12_040','AMA_M12_021','SAP_M12_041','BHO_M12_001','SHR_M12_030']],'m12_maala':[['DAD_M12_010','SAP_M12_042']],'m12_naacho':[['AMA_M12_022']],
},{'m12_himmat':[O('Main saath rahunga','m12_saath'),O('Baal zabardast hain!','m12_baal'),O('Laddoo bhi hain...','m12_laddoo')],
   'm12_bhaashan':[O('Gaon ki chai!','m12_chai'),O('Udhaar aur dosti','m12_dosti'),O('Mera style!','m12_style')],
   'm12_dil':[O('Taali Bholu ke liye','m12_dil_bholu'),O('Taali Dada ke liye','m12_dil_dada'),O('Taali Sheru ke liye','m12_dil_sheru')]},
 None,'story')
put('amma',[
 L('AMA_VIL_001','Suno suno! Jiski bakri meri chhat pe hai, utaar le!','सुनो सुनो! जिसकी बकरी मेरी छत पे है, उतार ले!'),
 L('AMA_VIL_002','Suno suno! Bijli aane wali hai. Kab? Yeh mat poocho!','सुनो सुनो! बिजली आने वाली है। कब? ये मत पूछो!'),
 L('AMA_VIL_003','Suno! Pump pe jhagda mat karo. Paani sabka, baalti meri!','सुनो! पंप पे झगड़ा मत करो। पानी सबका, बाल्टी मेरी!'),
 L('AMA_VIL_004','Suno suno! Kal mausam saaf rahega, agar baarish nahi hui toh.','सुनो सुनो! कल मौसम साफ़ रहेगा, अगर बारिश नहीं हुई तो।'),
 L('AMA_VIL_005','Sapuwa! Horn kam baja! Main so rahi hoon!','सपुवा! हॉर्न कम बजा! मैं सो रही हूँ!'),
 L('AMA_VIL_006','Suno suno! Masterji ki kitaab mili hai. Bilkul nayi hai!','सुनो सुनो! मास्टरजी की किताब मिली है। बिल्कुल नई है!'),
 L('AMA_VIL_007','Testing, testing! Awaaz aa rahi hai? Nahi? Phir bhi suno!','टेस्टिंग, टेस्टिंग! आवाज़ आ रही है? नहीं? फिर भी सुनो!'),
 L('AMA_VIL_008','Suno! Sher ko photo ke liye tang mat karo. Khud aayega!','सुनो! शेर को फ़ोटो के लिए तंग मत करो। ख़ुद आएगा!'),
 L('AMA_VIL_010','Kaun? Sapuwa? Loudspeaker mein ungli mat daal!','कौन? सपुवा? लाउडस्पीकर में उँगली मत डाल!'),
 L('SAP_AMA_001','Amma, aap dikhti kyun nahi ho?','अम्मा, आप दिखती क्यों नहीं हो?','neutral@0 smug@2','talk'),
 L('AMA_VIL_011','Shakal dekh ke log kaam maangte hain. Awaaz kaafi hai!','शक्ल देख के लोग काम माँगते हैं। आवाज़ काफ़ी है!'),
 L('SAP_AMA_002','Amma, koi kaam hai? Paise wala?','अम्मा, कोई काम है? पैसे वाला?','grin@0 smug@4','talk'),
 L('AMA_VIL_012','Hai! Mere liye sau tak ginti gin. Muft mein!','है! मेरे लिए सौ तक गिनती गिन। मुफ़्त में!'),
 L('SAP_AMA_003','Amma, aapki awaaz bahut meethi hai.','अम्मा, आपकी आवाज़ बहुत मीठी है।','grin@0 smug@4','talk'),
 L('AMA_VIL_013','Jhooth! Kal kisne bola tha ki kauwa bol raha hai?','झूठ! कल किसने बोला था कि कौवा बोल रहा है?'),
],{'amma_says':[[f'AMA_VIL_00{i}'] for i in (1,2,3,4,6,7,8)],'amma_horn':[['AMA_VIL_005']],
 'amma':[['AMA_VIL_010','SAP_AMA_001','AMA_VIL_011'],['SAP_AMA_002','AMA_VIL_012'],['SAP_AMA_003','AMA_VIL_013']]},
 None,{'amma_says':dict(rank='ambient',cooldown=100),'amma_horn':dict(rank='ambient',cooldown=240)})
put('things',[
 L('SAP_KAN_001','Arre, kancha! Bachpan mein main iska badshah tha.','अरे, कंचा! बचपन में मैं इसका बादशाह था।','shocked@0 grin@1'),
 L('SAP_KAN_002','Paanch kanche! Jeb mein sangeet baj raha hai.','पाँच कंचे! जेब में संगीत बज रहा है।','grin@0'),
 L('SAP_KAN_003','Das kanche! Masterji dekhte toh chheen lete.','दस कंचे! मास्टरजी देखते तो छीन लेते।','grin@0 scared@2'),
 L('SAP_KAN_004','Pandrah! Aadha khazaana mera hua.','पंद्रह! आधा ख़ज़ाना मेरा हुआ।','smug@0 grin@1'),
 L('SAP_KAN_005','Bees kanche! Ab toh jeb bhi izzat se bolti hai.','बीस कंचे! अब तो जेब भी इज़्ज़त से बोलती है।','smug@0'),
 L('SAP_KAN_006','Pachees! Bas paanch aur, phir raaj mera.','पच्चीस! बस पाँच और, फिर राज मेरा।','grin@0 smug@4'),
 L('SAP_KAN_007','Tees kanche! Kancha King Sapuwa ko salaam karo!','तीस कंचे! कंचा किंग सपुवा को सलाम करो!','laugh@0 smug@2'),
 L('SAP_WEA_001','Waah! Aaina hota toh khud sharma jaata.','वाह! आईना होता तो ख़ुद शर्मा जाता।','shocked@0 smug@1'),
 L('SAP_WEA_002','Style toh pehle bhi tha. Ab saboot hai.','स्टाइल तो पहले भी था। अब सबूत है।','smug@0 grin@5'),
 L('SAP_WEA_003','Ab koi dekhega toh do baar dekhega.','अब कोई देखेगा तो दो बार देखेगा।','grin@0'),
 L('SAP_WEA_004','Bina sajaawat ke bhi hero hoon main.','बिना सजावट के भी हीरो हूँ मैं।','smug@0'),
],{**{f'kancha_{n}':[[f'SAP_KAN_00{i+1}']] for i,n in enumerate((1,5,10,15,20,25,30))},'wear':[['SAP_WEA_001'],['SAP_WEA_002'],['SAP_WEA_003']],'wear_off':[['SAP_WEA_004']]})
mission('m09_udhaar_ki_diary','M09','Udhaar Ki Diary','M08','dada_diary',100,30,'Dada ki udhaar wali diary hawa mein udd gayi. Aath panne pakde, aur aadhe gaon ka raaz jaan liya.',
 [('pages','Catch the flying pages','page'),('sheru','Sheru wants to talk about his pages','sheru'),('back','Take the pages to Chunni Dada','clue_dada')])
mission('m10_laddoo_express','M10','Laddoo Express','M09','bhompu',110,30,'Pachaas laddoo, teen pahiye, aur peeche ek bhookha bail.',
 [('auto','Get in the auto','auto'),('load','Stop in the ring at the thatched house','laddoo_load'),('run','Drive through the rings! Bholu smells the laddoos','laddoo_ring'),('end','Stop in the ring at the bazaar','laddoo_end')])
mission('m11_chanda_chor_kaun','M11','Chanda Chor Kaun?','M10','bhompu',130,20,'Mele ka chanda gayab tha. Inspector Sapuwa ne chor pakda, aur maaf bhi kar diya.',
 [('clues','Find out who took the money box','clue'),('accuse','Tell Sarpanch Amma who it was','bhompu'),('hay','Look in the haystack','hay'),('back','Take the box to Sarpanch Amma','bhompu')])
mission('m12_gaon_ka_mela','M12','Gaon Ka Mela','M11','bhompu',200,50,'Poora gaon ek saath. Bholu bana Hero, aur Sapuwa ko mili maala. Kahani abhi baaki hai!',
 [('auto','Get in the auto','auto'),('find','Find Sheru at the water tank','m12_sheru'),('bring','Bring Sheru to the bazaar before it starts!','laddoo_end'),('stage','The fair begins!','bhompu')])
tales=dict(M01='Bholu pyaasa tha. Balti bhari, pachaas rupaye mile, aur ek bhaari dost.',M02='Teen ghar, chaar matke, ek auto. Kuch matke pahunche, kuch yaadein ban gaye.',M03='Ludo mein bail ko haraya. Usne haar maani, par ghoor ke.',
 M04='Sheru Bhai ko race mein haraya. Unke hisaab se galti hawa ki thi.',M05='Sheru ka chashma gayab tha. Bholu ki naak pe zyada jach raha tha.',M06='VIP ko gaon ghumaya. Ek bhi baal nahi hilna tha.',
 M07='Matka phodne ka muqabla. Patthar tha, nishaana tha, aur izzat ka sawaal.',M08='Bholu ne bazaar ko buffet samajh liya. Teekhi mirch ne sikhaya sabak.')
for f in sorted(os.listdir(D+'missions')):
    if not f.endswith('.json'): continue
    j=json.load(open(D+'missions/'+f))
    if j['id'] in tales: j['tale']=tales[j['id']]; json.dump(j,open(D+'missions/'+f,'w'),ensure_ascii=False,indent='\t')
story=dict(chapters=[
  dict(id='C1',title='Gaon Ka Hero',text='Sapuwa ko hero banna hai. Shuruaat: ek balti paani.',missions=['M01','M02','M03']),
  dict(id='C2',title='Sheru Bhai Aaye',text='Safed suit, kaala chashma, aur bahut saare baal.',missions=['M04','M05','M06','M07']),
  dict(id='C3',title='Bazaar Mein Bawaal',text='Jahan bazaar, wahan bawaal. Aur wahan Bholu.',missions=['M08','M09','M10','M11']),
  dict(id='C4',title='Gaon Ka Mela',text='Saal ka sabse bada din. Sab aayenge, Bholu bhi.',missions=['M12'])],
 feats=[dict(id=a,title=b,text=c,count=d,need=n,money=m) for a,b,c,d,n,m in [
  ('chai10','Chai Premi','Drink 10 chai','chai',10,50),('paan5','Paan Shaukeen','Eat 5 sweet paan','paan',5,40),('poor','Khaali Jeb','Try to buy something without money','poor',1,5),
  ('paheli3','Paheli Pandit','Solve 3 of Dada\'s riddles','paheli',3,40),('ludo3','Ludo Ustaad','Beat Bholu at Ludo 3 times','ludo_won',3,60),('horn50','Horn OK Please','Press the horn 50 times','horn',50,30),
  ('crash25','Crash Test','Bump into things 25 times','crash',25,30),('sprint','Naagin Express','Sprint 3000 metres','sprint',3000,50),('drive','Auto Raja','Drive 5000 metres','drive',5000,60),
  ('kancha10','Kancha Khiladi','Find 10 kanche','kancha',10,50),('kancha30','Kancha King','Find all 30 kanche','kancha',30,150),('bonus3','Ekdum Perfect','Finish 3 missions with the bonus','bonus',3,80),
  ('sheru10','Sheru Ka Yaar','Talk to Sheru 10 times','talk_sheru',10,30),('wear3','Fashion Show','Own 3 things to wear','wear',3,50),('replay5','Phir Se!','Play 5 missions again','again',5,60),('hero','Gaon Ka Hero','Finish the story of the village','M12',1,100)]],
 wear=[dict(id=a,name=b,hint=c,price=p,slot=s,need=n) for a,b,c,p,s,n in [
  ('topi','Laal Topi','For the sun and for style',60,'head',''),('pagdi','Kesariya Pagdi','Half the village will salute',150,'head',''),
  ('chashma','Kaala Chashma','Just like Sheru, only better',120,'eyes',''),('gamchha','Dada Ka Gamchha','For the honest one in mission 9',0,'neck','gamchha'),
  ('maala','Gende Ki Maala','For the one who brought all together',0,'neck','M12'),('sona','Kancha Haar','For the Kancha King',0,'neck','kancha30')]])
json.dump(story,open(D+'story.json','w'),ensure_ascii=False,indent='\t')
