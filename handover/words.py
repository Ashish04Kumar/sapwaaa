import json, os, sys
D = 'Assets/_Game/Data/'
WHO = {'SAP': 'Sapuwa', 'SHR': 'Sheru', 'DAD': 'Chunni Dada', 'BHO': 'Bholu'}
LOOKS = {'neutral', 'grin', 'smug', 'shocked', 'angry', 'sad', 'scared', 'laugh', 'peer'}
def L(id, text, say, look, gesture=None): return id, text, say, look, gesture
F = {}
F['m05_chashma_gayab'] = ([
 L('SHR_M05_001', 'Beta! Anarth ho gaya! Mera chashma gayab hai!', 'बेटा! अनर्थ हो गया! मेरा चश्मा ग़ायब है!', 'shocked@0 sad@4', 'no'),
 L('SAP_M05_001', 'Arre waah! Sheru Bhai ki aankhein bhi hain!', 'अरे वाह! शेरू भाई की आँखें भी हैं!', 'shocked@0 laugh@4', 'talk'),
 L('SHR_M05_002', 'Hanso mat! Bina chashme ke main sher nahi, billi lagta hoon.', 'हँसो मत! बिना चश्मे के मैं शेर नहीं, बिल्ली लगता हूँ।', 'angry@0 sad@5', 'talk'),
 L('SAP_M05_002', 'Subah se kahan kahan gaye the?', 'सुबह से कहाँ कहाँ गए थे?', 'smug@0', 'talk'),
 L('SHR_M05_003', 'Khaat pe leta, pump pe baal dhoye, phir Dada ki chai.', 'खाट पे लेटा, पंप पे बाल धोए, फिर दादा की चाय।', 'sad@0 grin@8', 'talk'),
 L('SAP_M05_003', 'Fikar mat karo. Jasoos Sapuwa case pe hai!', 'फ़िकर मत करो। जासूस सपुवा केस पे है!', 'smug@0 grin@3', 'talk'),
 L('SHR_M05_004', 'Mila kya? Jaldi karo, log mujhe pehchaan nahi rahe!', 'मिला क्या? जल्दी करो, लोग मुझे पहचान नहीं रहे!', 'sad@0 scared@4', 'talk'),
 L('SAP_M05_010', 'Khaat ke neeche ek chappal, do makkhi. Chashma nahi!', 'खाट के नीचे एक चप्पल, दो मक्खी। चश्मा नहीं!', 'smug@0 sad@7'),
 L('SAP_M05_011', 'Itne saare baal? Sher hai, ya purani rajai?', 'इतने सारे बाल? शेर है, या पुरानी रजाई?', 'shocked@0 laugh@5'),
 L('SAP_M05_012', 'Dada! Sheru ka chashma dekha kya?', 'दादा! शेरू का चश्मा देखा क्या?', 'neutral@0', 'talk'),
 L('DAD_M05_001', 'Chashma? Subah ek hero chai peene aaya tha. Chaar pair, do seeng!', 'चश्मा? सुबह एक हीरो चाय पीने आया था। चार पैर, दो सींग!', 'grin@0 laugh@8', 'laugh'),
 L('SAP_M05_013', 'Do seeng? Bholu!', 'दो सींग? भोलू!', 'shocked@0 grin@2'),
 L('SAP_M05_014', 'Ek minute... Bholu! Yeh chashma kahan se aaya?', 'एक मिनट... भोलू! ये चश्मा कहाँ से आया?', 'neutral@0 shocked@2', 'talk'),
 L('SAP_M05_020', 'Bholu! Tu toh bilkul film ka villain lag raha hai.', 'भोलू! तू तो बिल्कुल फ़िल्म का विलेन लग रहा है।', 'shocked@0 laugh@3', 'talk'),
 L('BHO_M05_001', 'HMMPH!', None, '', None),
 L('SAP_M05_021', 'Chalo, chashma wapas do. Sheru ro raha hai.', 'चलो, चश्मा वापस दो। शेरू रो रहा है।', 'smug@0 sad@4', 'talk'),
 L('BHO_M05_002', 'HMMMMMPHHH!', None, '', None),
 L('SAP_M05_022', 'Achha! Pehle ghaas, phir chashma? Pakka business hai tera.', 'अच्छा! पहले घास, फिर चश्मा? पक्का बिज़नेस है तेरा।', 'shocked@0 smug@5', 'talk'),
 L('SAP_M05_030', 'Bail ke liye waiter ban gaya main!', 'बैल के लिए वेटर बन गया मैं!', 'sad@0 smug@3'),
 L('SAP_M05_040', 'Yeh lo hero, special thali! Ab chashma utaaro.', 'ये लो हीरो, स्पेशल थाली! अब चश्मा उतारो।', 'grin@0 smug@5', 'talk'),
 L('SAP_M05_041', 'Waah! Yeh toh mujhpe zyada jach raha hai.', 'वाह! ये तो मुझपे ज़्यादा जच रहा है।', 'grin@0 smug@3', 'talk'),
 L('BHO_M05_003', 'HMMPH!', None, '', None),
 L('SHR_M05_040', 'Mera chashma! Par yeh teri naak pe kyun hai?', 'मेरा चश्मा! पर ये तेरी नाक पे क्यों है?', 'grin@0 angry@2', 'talk'),
 L('SAP_M05_050', 'Check kar raha tha. Isme sab kuch kaala dikhta hai!', 'चेक कर रहा था। इसमें सब कुछ काला दिखता है!', 'smug@0 grin@4', 'talk'),
 L('SHR_M05_041', 'Ab duniya phir se mujhe dekh sakti hai. Kiske paas tha?', 'अब दुनिया फिर से मुझे देख सकती है। किसके पास था?', 'smug@0 peer@8', 'talk'),
 L('SAP_M05_051', 'Bholu ke paas. Uspe tumse zyada jach raha tha.', 'भोलू के पास। उसपे तुमसे ज़्यादा जच रहा था।', 'smug@0 laugh@5', 'talk'),
 L('SHR_M05_042', 'Bail ne pehna? Ab isko teen baar dhona padega!', 'बैल ने पहना? अब इसको तीन बार धोना पड़ेगा!', 'shocked@0 sad@3', 'no'),
], {
 'm05_start': [['SHR_M05_001', 'SAP_M05_001', 'SHR_M05_002', 'SAP_M05_002', 'SHR_M05_003', 'SAP_M05_003']],
 'm05_wait': [['SHR_M05_004']], 'm05_cot': [['SAP_M05_010']], 'm05_pump': [['SAP_M05_011']],
 'm05_dada': [['SAP_M05_012', 'DAD_M05_001', 'SAP_M05_013']], 'm05_early': [['SAP_M05_014', 'BHO_M05_001', 'SAP_M05_021', 'BHO_M05_002', 'SAP_M05_022']],
 'm05_bholu': [['SAP_M05_020', 'BHO_M05_001', 'SAP_M05_021', 'BHO_M05_002', 'SAP_M05_022']], 'm05_hay': [['SAP_M05_030']],
 'm05_give': [['SAP_M05_040']], 'm05_wear': [['SAP_M05_041', 'BHO_M05_003']],
 'm05_back': [['SHR_M05_040', 'SAP_M05_050']], 'm05_end': [['SHR_M05_041', 'SAP_M05_051', 'SHR_M05_042']]})
F['m06_vip_savaari'] = ([
 L('SHR_M06_001', 'Beta, aaj Sheru Bhai gaon ka daura karenge. Gaadi lao!', 'बेटा, आज शेरू भाई गाँव का दौरा करेंगे। गाड़ी लाओ!', 'smug@0 grin@8', 'talk'),
 L('SAP_M06_001', 'Gaadi? Mere paas toh teen pahiye wali hai.', 'गाड़ी? मेरे पास तो तीन पहिए वाली है।', 'shocked@0 grin@4', 'talk'),
 L('SHR_M06_002', 'Teen pahiye, lekin VIP ek. Bas mere baal nahi hilne chahiye!', 'तीन पहिए, लेकिन वीआईपी एक। बस मेरे बाल नहीं हिलने चाहिए!', 'peer@0 smug@5', 'hair'),
 L('SAP_M06_002', 'Itna gel lagaya hai, toofan bhi nahi hila sakta.', 'इतना जेल लगाया है, तूफ़ान भी नहीं हिला सकता।', 'smug@0 laugh@4', 'talk'),
 L('SHR_M06_010', 'Naye baal, naya safar. Is baar aaraam se, haan?', 'नए बाल, नया सफ़र। इस बार आराम से, हाँ?', 'smug@0 peer@4', 'talk'),
 L('SAP_M06_010', 'Is baar chai bhi nahi chhalkegi. Promise!', 'इस बार चाय भी नहीं छलकेगी। प्रॉमिस!', 'grin@0', 'talk'),
 L('SHR_M06_020', 'Hmm, limousine thodi chhoti hai. Chalo, pehle Dada ko jalaate hain!', 'हम्म, लिमोज़ीन थोड़ी छोटी है। चलो, पहले दादा को जलाते हैं!', 'peer@0 grin@5', 'talk'),
 L('DAD_M06_001', 'Auto mein sher? Zamaana badal gaya, beta!', 'ऑटो में शेर? ज़माना बदल गया, बेटा!', 'shocked@0 laugh@3', 'laugh'),
 L('SHR_M06_030', 'Dada, chai ka bill bhej dena. Bank ko.', 'दादा, चाय का बिल भेज देना। बैंक को।', 'smug@0 peer@6', 'talk'),
 L('SHR_M06_031', 'Waah! Itna bada cup? Kisne jeeta?', 'वाह! इतना बड़ा कप? किसने जीता?', 'shocked@0 grin@4', 'talk'),
 L('SAP_M06_031', 'Sheru Bhai, woh paani ki tanki hai.', 'शेरू भाई, वो पानी की टंकी है।', 'smug@0 laugh@4'),
 L('SHR_M06_032', 'Pata hai! Main tera test le raha tha.', 'पता है! मैं तेरा टेस्ट ले रहा था।', 'shocked@0 smug@2', 'talk'),
 L('SHR_M06_033', 'Ab mere fan se milna hai. Horn baja ke!', 'अब मेरे फ़ैन से मिलना है। हॉर्न बजा के!', 'grin@0 smug@6', 'talk'),
 L('SHR_M06_040', 'Dekha? Mera sabse bada fan! Autograph maang raha hai.', 'देखा? मेरा सबसे बड़ा फ़ैन! ऑटोग्राफ़ माँग रहा है।', 'grin@0 smug@5', 'talk'),
 L('SAP_M06_040', 'Autograph nahi, ghaas maang raha hai.', 'ऑटोग्राफ़ नहीं, घास माँग रहा है।', 'laugh@0'),
 L('SHR_M06_050', 'Ek baal bhi nahi hila! Tu driver nahi, kalakaar hai.', 'एक बाल भी नहीं हिला! तू ड्राइवर नहीं, कलाकार है।', 'grin@0 smug@5', 'hair'),
 L('SAP_M06_050', 'Kalakaar ko paise zyada milte hain, Sheru Bhai!', 'कलाकार को पैसे ज़्यादा मिलते हैं, शेरू भाई!', 'grin@0'),
 L('SHR_M06_051', 'Safar achha tha. Par mere baal ab jhaadu lagte hain!', 'सफ़र अच्छा था। पर मेरे बाल अब झाड़ू लगते हैं!', 'grin@0 sad@3', 'hair'),
 L('SAP_M06_051', 'Naya style hai! Shehar mein log iske paise dete hain.', 'नया स्टाइल है! शहर में लोग इसके पैसे देते हैं।', 'laugh@0'),
 L('SHR_M06_060', 'Arre! Mere baal!', 'अरे! मेरे बाल!', 'scared@0', 'talk'),
 L('SHR_M06_061', 'Gaadi chala raha hai, ya ladaai kar raha hai?', 'गाड़ी चला रहा है, या लड़ाई कर रहा है?', 'angry@0', 'talk'),
 L('SHR_M06_062', 'Brake naam ki cheez suni hai kabhi?', 'ब्रेक नाम की चीज़ सुनी है कभी?', 'peer@0 angry@4', 'talk'),
 L('SHR_M06_065', 'Dheere beta! Hawa baalon mein ghus rahi hai.', 'धीरे बेटा! हवा बालों में घुस रही है।', 'scared@0 sad@2', 'talk'),
 L('SHR_M06_066', 'Yeh auto hai, rocket nahi!', 'ये ऑटो है, रॉकेट नहीं!', 'shocked@0 angry@3', 'talk'),
 L('SHR_M06_070', 'Rok! Rok gaadi! Mere baal dekh, lagta hai bijli giri hai!', 'रोक! रोक गाड़ी! मेरे बाल देख, लगता है बिजली गिरी है!', 'angry@0 sad@3', 'talk'),
 L('SAP_M06_070', 'Bijli nahi, meri driving thi.', 'बिजली नहीं, मेरी ड्राइविंग थी।', 'sad@0 smug@2'),
 L('SHR_M06_071', 'Main paidal jaa raha hoon!', 'मैं पैदल जा रहा हूँ!', 'angry@0', 'talk'),
 L('SHR_M06_075', 'Driver kahan bhaag raha hai? Meter chalu hai!', 'ड्राइवर कहाँ भाग रहा है? मीटर चालू है!', 'peer@0 angry@5', 'talk'),
], {
 'm06_start': [['SHR_M06_001', 'SAP_M06_001', 'SHR_M06_002', 'SAP_M06_002']], 'm06_again': [['SHR_M06_010', 'SAP_M06_010']],
 'm06_in': [['SHR_M06_020']], 'm06_shop': [['DAD_M06_001', 'SHR_M06_030']], 'm06_tank': [['SHR_M06_031', 'SAP_M06_031', 'SHR_M06_032', 'SHR_M06_033']],
 'm06_fan': [['SHR_M06_040', 'SAP_M06_040']], 'm06_end_good': [['SHR_M06_050', 'SAP_M06_050']], 'm06_end': [['SHR_M06_051', 'SAP_M06_051']],
 'm06_knock': [['SHR_M06_060'], ['SHR_M06_061'], ['SHR_M06_062']], 'm06_wind': [['SHR_M06_065'], ['SHR_M06_066']],
 'm06_fail': [['SHR_M06_070', 'SAP_M06_070', 'SHR_M06_071']], 'm06_left': [['SHR_M06_075']]})
F['m07_matka_phod'] = ([
 L('SHR_M07_001', 'Beta, sher ka nishaana kabhi chookta nahi.', 'बेटा, शेर का निशाना कभी चूकता नहीं।', 'smug@0', 'talk'),
 L('SAP_M07_001', 'Achha? Kal toh chai bhi munh ke bahar gayi thi.', 'अच्छा? कल तो चाय भी मुँह के बाहर गई थी।', 'shocked@0 laugh@3', 'talk'),
 L('SHR_M07_002', 'Deewar pe matke hain. Paanch patthar tere, paanch mere!', 'दीवार पे मटके हैं। पाँच पत्थर तेरे, पाँच मेरे!', 'grin@0 smug@4', 'talk'),
 L('SAP_M07_002', 'Matke kiske hain?', 'मटके किसके हैं?', 'neutral@0', 'talk'),
 L('SHR_M07_003', 'Toot jaayenge, toh kisi ke nahi.', 'टूट जाएँगे, तो किसी के नहीं।', 'peer@0 grin@3', 'yes'),
 L('SHR_M07_010', 'Naye matke, purana haarne wala. Aa jaa!', 'नए मटके, पुराना हारने वाला। आ जा!', 'smug@0 laugh@5', 'talk'),
 L('SAP_M07_010', 'Kal raat sapne mein practice ki hai!', 'कल रात सपने में प्रैक्टिस की है!', 'smug@0 grin@4', 'talk'),
 L('SHR_M07_020', 'Pehle tu. Mehmaan pehle, champion baad mein.', 'पहले तू। मेहमान पहले, चैंपियन बाद में।', 'grin@0 smug@4', 'talk'),
 L('SAP_M07_030', 'Phoota! Ek dum beech mein.', 'फूटा! एक दम बीच में।', 'laugh@0'),
 L('SAP_M07_031', 'Dhadaam! Matka gaya, izzat bachi.', 'धड़ाम! मटका गया, इज़्ज़त बची।', 'grin@0'),
 L('SAP_M07_032', 'Isko kehte hain nishaana!', 'इसको कहते हैं निशाना!', 'smug@0 grin@3'),
 L('SAP_M07_040', 'Arre! Patthar hi tedha tha.', 'अरे! पत्थर ही टेढ़ा था।', 'shocked@0 sad@2'),
 L('SAP_M07_041', 'Yeh toh warning thi. Agla pakka!', 'ये तो वॉर्निंग थी। अगला पक्का!', 'smug@0 angry@4'),
 L('SHR_M07_030', 'Dekha? Aankh band karke!', 'देखा? आँख बंद करके!', 'grin@0 smug@1'),
 L('SHR_M07_031', 'Matka sher se darr gaya.', 'मटका शेर से डर गया।', 'laugh@0'),
 L('SHR_M07_032', 'Style dekha? Style!', 'स्टाइल देखा? स्टाइल!', 'smug@0 grin@2', 'hair'),
 L('SHR_M07_040', 'Hawa! Hawa ne dhakka diya.', 'हवा! हवा ने धक्का दिया।', 'shocked@0 sad@1', 'no'),
 L('SHR_M07_041', 'Sooraj aankh mein tha.', 'सूरज आँख में था।', 'sad@0', 'no'),
 L('SAP_M07_045', 'Sheru Bhai, chashma pehen ke bhi?', 'शेरू भाई, चश्मा पहन के भी?', 'smug@0 laugh@4'),
 L('SHR_M07_042', 'Baal aankh mein aa gaye!', 'बाल आँख में आ गए!', 'shocked@0 sad@2', 'hair'),
 L('DAD_M07_001', 'Kaun phod raha hai mere matke? Ginn raha hoon main!', 'कौन फोड़ रहा है मेरे मटके? गिन रहा हूँ मैं!', 'angry@0', None),
 L('SHR_M07_050', 'Barabar? Sher barabar nahi khelta. Ek aur!', 'बराबर? शेर बराबर नहीं खेलता। एक और!', 'shocked@0 angry@1', 'no'),
 L('SHR_M07_060', 'Theek hai, tu jeeta. Par mera wala style mein phoota!', 'ठीक है, तू जीता। पर मेरा वाला स्टाइल में फूटा!', 'sad@0 smug@4', 'talk'),
 L('SAP_M07_060', 'Matka style se nahi, patthar se phoota hai.', 'मटका स्टाइल से नहीं, पत्थर से फूटा है।', 'laugh@0', 'talk'),
 L('DAD_M07_060', 'Aur paise kaun dega? Dono idhar aao!', 'और पैसे कौन देगा? दोनों इधर आओ!', 'angry@0', None),
 L('SHR_M07_061', 'Beta... bhaag!', 'बेटा... भाग!', 'scared@0', None),
 L('SHR_M07_070', 'Sher ka nishaana, sher ka mukut!', 'शेर का निशाना, शेर का मुकुट!', 'laugh@0', 'dance'),
 L('SAP_M07_070', 'Mukut nahi, matka pehen lo.', 'मुकुट नहीं, मटका पहन लो।', 'smug@0 laugh@2', 'talk'),
 L('SHR_M07_071', 'Jal mat, beta. Practice kar ke aana.', 'जल मत, बेटा। प्रैक्टिस कर के आना।', 'peer@0 smug@3', 'talk'),
], {
 'm07_start': [['SHR_M07_001', 'SAP_M07_001', 'SHR_M07_002', 'SAP_M07_002', 'SHR_M07_003']], 'm07_again': [['SHR_M07_010', 'SAP_M07_010']],
 'm07_ready': [['SHR_M07_020']], 'm07_hit': [['SAP_M07_030'], ['SAP_M07_031'], ['SAP_M07_032']], 'm07_miss': [['SAP_M07_040'], ['SAP_M07_041']],
 'm07_his_hit': [['SHR_M07_030'], ['SHR_M07_031'], ['SHR_M07_032']], 'm07_his_miss': [['SHR_M07_040'], ['SHR_M07_041', 'SAP_M07_045'], ['SHR_M07_042']],
 'm07_dada': [['DAD_M07_001']], 'm07_tie': [['SHR_M07_050']], 'm07_won': [['SHR_M07_060', 'SAP_M07_060', 'DAD_M07_060', 'SHR_M07_061']],
 'm07_lost': [['SHR_M07_070', 'SAP_M07_070', 'SHR_M07_071']]})
F['m08_bazaar_mein_bholu'] = ([
 L('DAD_M08_001', 'Beta! Aaj haat laga hai, aur saare dukaandaar khaana khaane gaye.', 'बेटा! आज हाट लगा है, और सारे दुकानदार खाना खाने गए।', 'grin@0 sad@6', 'talk'),
 L('SAP_M08_001', 'Toh sabzi ke paas kaun hai?', 'तो सब्ज़ी के पास कौन है?', 'neutral@0', 'talk'),
 L('DAD_M08_002', 'Bholu!', 'भोलू!', 'scared@0'),
 L('SAP_M08_002', 'Waah, Bholu chowkidaar ban gaya?', 'वाह, भोलू चौकीदार बन गया?', 'grin@0', 'talk'),
 L('DAD_M08_003', 'Chowkidaar nahi, grahak! Bina paise wala!', 'चौकीदार नहीं, ग्राहक! बिना पैसे वाला!', 'angry@0 shocked@3', 'talk'),
 L('SAP_M08_003', 'Bina paise wala grahak toh main hoon! Abhi jaata hoon.', 'बिना पैसे वाला ग्राहक तो मैं हूँ! अभी जाता हूँ।', 'shocked@0 smug@7', 'talk'),
 L('DAD_M08_010', 'Woh bail phir ghus gaya! Is baar jaldi bhaag, beta.', 'वो बैल फिर घुस गया! इस बार जल्दी भाग, बेटा।', 'angry@0 scared@5', 'talk'),
 L('SHR_M08_001', 'Beta! Main yahan upar hoon. Nazar rakh raha hoon!', 'बेटा! मैं यहाँ ऊपर हूँ। नज़र रख रहा हूँ!', 'scared@0 smug@5'),
 L('SAP_M08_010', 'Sheru Bhai, aap thele pe kyun chadhe ho?', 'शेरू भाई, आप ठेले पे क्यों चढ़े हो?', 'shocked@0 laugh@5', 'talk'),
 L('SHR_M08_002', 'Upar se plan achha dikhta hai. Tu neeche sambhaal!', 'ऊपर से प्लान अच्छा दिखता है। तू नीचे सँभाल!', 'smug@0 scared@6'),
 L('SAP_M08_020', 'Hatt! Yeh salad bar nahi hai!', 'हट! ये सलाद बार नहीं है!', 'angry@0'),
 L('SAP_M08_021', 'Chal hatt! Pehle bill bhar!', 'चल हट! पहले बिल भर!', 'angry@0 smug@2'),
 L('SAP_M08_022', 'Bholu! Santra chhod, tameez pakad!', 'भोलू! संतरा छोड़, तमीज़ पकड़!', 'shocked@0 angry@1'),
 L('SHR_M08_020', 'Left! Left! Nahi, doosra wala left!', 'लेफ़्ट! लेफ़्ट! नहीं, दूसरा वाला लेफ़्ट!', 'shocked@0 angry@2'),
 L('SHR_M08_021', 'Wahan gaya! Main darta nahi, bas bata raha hoon.', 'वहाँ गया! मैं डरता नहीं, बस बता रहा हूँ।', 'scared@0 smug@2'),
 L('SAP_M08_030', 'Nahi Bholu! Woh laal wali mirchi hai!', 'नहीं भोलू! वो लाल वाली मिर्ची है!', 'shocked@0 scared@3', 'no'),
 L('BHO_M08_001', 'HMMMMMPHHH!', None, '', None),
 L('SHR_M08_030', 'Beta, uske kaan se dhuaan nikal raha hai!', 'बेटा, उसके कान से धुआँ निकल रहा है!', 'shocked@0 laugh@5'),
 L('SAP_M08_031', 'Pump ki taraf bhaaga! Ruk hero, main aaya!', 'पंप की तरफ़ भागा! रुक हीरो, मैं आया!', 'shocked@0 grin@4'),
 L('SAP_M08_040', 'Phir se paani? Tu har mission mein pyaasa hai!', 'फिर से पानी? तू हर मिशन में प्यासा है!', 'smug@0 laugh@3'),
 L('SAP_M08_041', 'Agli baar mirchi khaane se pehle poochh lena.', 'अगली बार मिर्ची खाने से पहले पूछ लेना।', 'smug@0 grin@4', 'talk'),
 L('BHO_M08_002', 'HMMPH!', None, '', None),
 L('SHR_M08_050', 'Dekha? Meri ek dahaad, aur bail line pe!', 'देखा? मेरी एक दहाड़, और बैल लाइन पे!', 'smug@0 grin@5'),
 L('SAP_M08_050', 'Dahaad? Aap toh thele pe kaanp rahe the.', 'दहाड़? आप तो ठेले पे काँप रहे थे।', 'shocked@0 laugh@3', 'talk'),
 L('SHR_M08_051', 'Kaanp nahi raha tha. Vibration mode pe tha!', 'काँप नहीं रहा था। वाइब्रेशन मोड पे था!', 'angry@0 smug@4'),
 L('SAP_M08_051', 'Toh ab silent mode pe neeche aa jao, Sheru Bhai.', 'तो अब साइलेंट मोड पे नीचे आ जाओ, शेरू भाई।', 'smug@0 laugh@6', 'talk'),
 L('SHR_M08_060', 'Beta, poora haat uske pet mein chala gaya!', 'बेटा, पूरा हाट उसके पेट में चला गया!', 'shocked@0 sad@4'),
 L('SAP_M08_060', 'Ab Dada mujhe hi sabzi bana denge.', 'अब दादा मुझे ही सब्ज़ी बना देंगे।', 'scared@0 sad@4', 'talk'),
], {
 'm08_start': [['DAD_M08_001', 'SAP_M08_001', 'DAD_M08_002', 'SAP_M08_002', 'DAD_M08_003', 'SAP_M08_003']], 'm08_again': [['DAD_M08_010']],
 'm08_arrive': [['SHR_M08_001', 'SAP_M08_010', 'SHR_M08_002']], 'm08_shoo1': [['SAP_M08_020']], 'm08_shoo2': [['SAP_M08_022']], 'm08_shoo3': [['SAP_M08_021']],
 'm08_run': [['SHR_M08_020'], ['SHR_M08_021']], 'm08_mirchi': [['SAP_M08_030', 'BHO_M08_001', 'SHR_M08_030', 'SAP_M08_031']],
 'm08_pump': [['SAP_M08_040']], 'm08_drunk': [['SAP_M08_041', 'BHO_M08_002']],
 'm08_end': [['SHR_M08_050', 'SAP_M08_050', 'SHR_M08_051', 'SAP_M08_051']], 'm08_fail': [['SHR_M08_060', 'SAP_M08_060']]})
M = [
 dict(id='M05', title='Chashma Gayab', after='M04', money=60, bonus=20, **{'from': 'sheru'}, steps=[
  dict(id='cot', text='Search the string bed', target='clue_cot'), dict(id='pump', text='Search the hand pump', target='clue_pump'),
  dict(id='dada', text='Ask Chunni Dada at the shop', target='clue_dada'), dict(id='bholu', text='Four legs, two horns... go to Bholu!', target='bull'),
  dict(id='hay', text='Fetch some hay from the haystack', target='hay'), dict(id='feed', text='Give Bholu the hay', target='bull'),
  dict(id='back', text='Take the sunglasses back to Sheru', target='sheru')]),
 dict(id='M06', title='VIP Savaari', after='M05', money=90, bonus=30, **{'from': 'sheru'}, steps=[
  dict(id='fetch', text='Get in the auto', target='auto'), dict(id='pick', text='Stop beside Sheru', target='sheru'),
  dict(id='shop', text='Stop in the ring at the shop', target='vip_shop'), dict(id='tank', text='Stop in the ring at the water tank', target='vip_tank'),
  dict(id='fan', text='Stop in the ring near Bholu and press HORN', target='vip_fan'), dict(id='end', text='Goodbye, Sheru Bhai!', target='sheru')]),
 dict(id='M07', title='Matka Phod', after='M06', money=100, **{'from': 'sheru'}, steps=[
  dict(id='come', text='Go to the wall with the pots', target='pots_line'), dict(id='throw', text='Tap when the ring is on a pot!', target='pots_line')]),
 dict(id='M08', title='Bazaar Mein Bholu', after='M07', money=120, bonus=30, **{'from': 'haat_dada'}, steps=[
  dict(id='go', text='Run to the bazaar', target='haat'), dict(id='shoo', text='Shoo Bholu away from the stalls!', target='bull'),
  dict(id='water', text='Pump water for Bholu', target='pump'), dict(id='back', text='Tell Sheru that it is safe', target='haat_cart')]),
]
SOUND = {'BHO_M05_001': 'bull_short', 'BHO_M05_002': 'bull_long', 'BHO_M05_003': 'bull_short', 'BHO_M08_001': 'bull_long', 'BHO_M08_002': 'bull_short'}
def out(path, d):
    with open(path, 'w') as f: f.write(json.dumps(d, ensure_ascii=False, indent='\t') + '\n')
ids = {}
for name, (lines, talks) in F.items():
    j = {'lines': {}, 'talks': talks}
    for id, text, say, look, gesture in lines:
        l = {'who': WHO[id[:3]], 'text': text}
        if say:
            assert len(text.split()) == len(say.split()), (id, len(text.split()), len(say.split()))
            l['say'] = say
        else: l['sound'] = SOUND[id]
        if look:
            l['look'] = look.split()
            for x in l['look']:
                a, n = x.split('@'); assert a in LOOKS and int(n) < len(text.split()), (id, x); assert a != 'peer' or id[:3] == 'SHR', id
        if gesture: l['gesture'] = gesture
        assert id not in j['lines']; j['lines'][id] = l
    used = {i for v in talks.values() for t in v for i in t}
    assert used == set(j['lines']), used ^ set(j['lines'])
    out(D + f'dialogue/{name}.json', j)
    ids[name] = [i for i, l in j['lines'].items() if 'say' in l and not os.path.exists(f'Assets/_Game/Audio/voice/generated/{i}.ogg')]
for m, n in zip(M, F): out(D + f'missions/{n}.json', m)
for n, i in ids.items(): open(f'{sys.argv[1]}/{n}.ids', 'w').write(' '.join(i))
print({n: (len(F[n][0]), len(i)) for n, i in ids.items()})
