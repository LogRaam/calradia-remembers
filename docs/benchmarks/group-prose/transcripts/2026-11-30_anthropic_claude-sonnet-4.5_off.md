# The ransom table (ransom), simulated
Inner lives on, dramaturge on, scene keeper on (23 readings).
Prose anthropic/claude-sonnet-4.5 reasoning off (21 calls), NSFW fallback x-ai/grok-4.20 (0 calls), dramaturge on the prose model (9), judge deepseek/deepseek-v4.1-flash (25), inner lives (28), interpreter deepseek/deepseek-v4.1-flash (4). Cost: prose+dramaturge $0.2558, NSFW fallback $0.0000, judge+minds+interpreter $0.0213. 1.7 min. Wait before each NPC line: mean 5.3 s, longest 6.2 s.
Garreth (the player: first line scripted, then played by the prose model). Ermengarde: ; Hugo: You want to know what Garreth has heard in Count Derthert's camp, whether the count means to ransom Lord Aimery or let him rot, and whether anyone whispers that the castellan might profit from the heir's long absence.; Yusra: You have seen the household's grain stores and know they will not last the winter at the current rate, not with Count Derthert's levies so close and hungry men on the roads; you need to know whether Lady Ermengarde can pay the ransom her son will demand, or whether this castle will become another debt your house must write against future profit.

*The solar of Castle Varnovapol.*

## The scene
**Garreth** *(to Ermengarde)*: My lady. Your son is alive and in my camp, a mile down the road. Four thousand denars and he sleeps in his own bed tomorrow.

**Ermengarde** *(to Garreth)*: *She does not move, watching him as she might watch a horse trader.* What proof do you bring that he lives, and that you hold him?

**Garreth** *(to Ermengarde)*: *He draws Aimery's sword from his belt and lays it flat on the table between them, the pommel toward her, a blade she would know.* I took this from his hand at the bridge.

**Ermengarde** *(to Garreth)*: *She lets her gaze rest on the blade but does not reach for it.* A sword tells me you took it. Bring me a letter in his hand, or send him to the gate under truce to speak where I can hear him.

**Garreth** *(to Ermengarde)*: *He leaves the sword where it lies and steps back from the table.* My lady, your son took a fever two nights past. He cannot ride, and I will not carry him here to worsen it for your satisfaction.

**Ermengarde** *(to Garreth)*: *She rises slowly, her hands flat on the table.* Then send me your camp physician with a token only Aimery would carry, a ring, a letter, something sworn before a witness I can question. I will not pay four thousand denars on a sword and a fever I cannot see.

> *A rider comes into the yard below, wearing Count Derthert's colours, and calls for the castellan.*

**Garreth** *(to Hugo)*: *He turns his head toward the window, then back to the castellan.* You're wanted below.

**Ermengarde** *(to Hugo)*: *She glances toward the window, then back to Hugo.* Go. I will hear what the Count's man wants myself.

**Garreth** *(to Ermengarde)*: *He rests his hand on the table beside the sword, not touching the blade.* Count Derthert's levies are a day's ride from here, my lady, and my camp lies between them and your gate. Whatever news that rider brings, it will not make your son's ransom cheaper.

> *The rain strengthens to a downpour, and somewhere below a shutter tears loose and bangs against stone.*

**Garreth** *(to Ermengarde)*: *He lifts his hand from the table and turns slightly toward the window, listening to the rain.* Send your witness to my camp at first light, then. My surgeon will show him the fever and whatever token you require, and you'll have your proof before midday.

**Garreth** *(to Ermengarde)*: *He glances toward the door, then back to her.* If the Count means to move against me, my lady, you'll want this settled before his vanguard reaches the crossroads.

**Garreth** *(to Ermengarde)*: *He looks back at the sword on the table, then meets her eyes.* I'll take three thousand now and the rest when you have him back, if you cannot raise it all tonight.

**Garreth** *(to Ermengarde)*: *He steps away from the table entirely, letting his hands fall to his sides.* The fever worsens each night, and I've no interest in returning a corpse for half the price.

> *The brazier spits and settles, and a log breaks in the hearth downstairs, sending voices and laughter up through the floor.*

**Garreth** *(to Ermengarde)*: *He takes a step toward the door, then stops.* Send Yusra with the three thousand at dawn, and I'll have your son on a litter by the postern gate before the Count's outriders reach my sentries.

## Why each turn went as it did (judge -> referee, scene reader)
- composed opening for Ermengarde: the check found it invents a shown secret | concern: You have one hundred and fifty denars short of what the free company will ask, and Hugo says the grain stores will not last the winter if you sell more; you need Garreth to bring you a way forward that does not make you beg or bend the knee to Derthert, who would see weakness and press his advantage. | tension: Garreth has been three days absent from the castle while Aimery lies in a mercenary's tent, and you have not forgotten it. | events: A servant comes in from the rain with word that riders are on the eastern road, too far yet to name their colours. / The fire splits a log and sends sparks across the hearthstones, and Yusra draws her feet back with a sharp breath.
- composed opening for Hugo: composed and checked: nothing invented; 2 of 2 events kept | concern: You want to know what Garreth has heard in Count Derthert's camp, whether the count means to ransom Lord Aimery or let him rot, and whether anyone whispers that the castellan might profit from the heir's long absence. | tension: You remember this sellsword's loose tongue and love of complaint, and you wonder what brings them to your solar now, with Yusra's keen ears listening and the lady's grief still raw. | events: A rider comes into the yard below, wearing Count Derthert's colours, and calls for the castellan. / The brazier spits and settles, and a log breaks in the hearth downstairs, sending voices and laughter up through the floor.
- composed opening for Yusra: composed and checked: nothing invented; 2 of 2 events kept | concern: You have seen the household's grain stores and know they will not last the winter at the current rate, not with Count Derthert's levies so close and hungry men on the roads; you need to know whether Lady Ermengarde can pay the ransom her son will demand, or whether this castle will become another debt your house must write against future profit. | tension: You changed Garreth's pay chest to letters of credit last spring, which means Garreth knows you saw the sum, less than a captain of reputation should carry, and may wonder what else your house's eyes have noted. | events: A servant enters with word that the mill on the eastern road has gone dark, and the miller has not been seen since yesterday. / The rain strengthens to a downpour, and somewhere below a shutter tears loose and bangs against stone.

**Beat 1**
- after Garreth: Ermengarde Urgent {low ,  interest: she must learn whether this is true before she commits a word} [to] (held-back fury); Hugo High {high ,  opportunity: a live heir and a ransom are the hinge of everything he wants}; Yusra High {low ,  opportunity: the ransom figure is a lever, but the lady must name her own means first}->Low (calculating) => Ermengarde
  - Hugo changes: Garreth names a living son and a price, so the heir is no longer absent but a lever in the room. (now cold, caught off guard; wants: the same ,  learn what Garreth knows of Derthert's intent and whether the castellan is named ,  but now also to keep the boy's return from being bought in a way that exposes him.)
- after Ermengarde: Hugo High {low, interest: the sum is more than the treasury holds, and the answer will show whether garreth is derthert's or his own man.}->Low; Yusra Low {low, interest: the captain's proof or its absence is the hinge on which her own question turns}->None => BackToPlayer

**Beat 2**
- dramaturge: progress: nothing | repeating: none | untapped: Hugo's burned letter and whether Garreth knows Derthert wants the heir gone | move: event 1
- after Garreth: Ermengarde Low {low, interest: the sword is proof of the taking, not of the living, and she will not pay for a corpse} [to]; Hugo Low {low, interest: the sword is proof enough of the boy's fate, but the price and the sender matter more than the blade}; Yusra Low {low, opportunity ,  a sword proves a fight, not a living hostage, and the gap is worth coin}->None => Ermengarde
- after Ermengarde: Hugo Low {low, opportunity: garreth's demand and the sword are new pieces on the board, and a castellan who says too much now shows his hand.}->None; Yusra Low->None => BackToPlayer

**Beat 3**
- dramaturge: progress: <Ermengarde has rejected the sword as proof and demanded better evidence (letter or Aimery himself), forcing Garreth to either produce what he may not have or reveal weakness> | repeating: <none> | untapped: <Aimery's worsening fever means time works against Garreth, but no one here knows it yet> | move: <none>
- after Garreth: Ermengarde High {high, fear for her son's life presses her to speak before she has proof} [to] (cold suspicion); Hugo Low {low, opportunity: garreth's price and his refusal are the opening to learn who else in derthert's camp knows the heir lives.}; Yusra Low {low, opportunity: a fever is a bargaining fact, and the lady's answer to it will price her}->None => Ermengarde
  - Ermengarde changes: Garreth's refusal to bring Aimery to the gate turns a fever from a bargaining point into a threat to her son's life, and she now reads the whole demand as extortion under duress. (now cold fury, checked; wants: the same, Aimery back alive, but now she must weigh paying against the risk that delay kills him)
  - Hugo changes: Garreth's refusal to bring the fevered boy to the gate tells Hugo the man means to hold him until paid, so the ransom will not resolve itself and the count's offer grows nearer. (now cold, cornered; wants: the same, learn what Garreth knows of Derthert's intent and whether the castellan is named, but now also to keep the boy's return from being bought in a way that exposes him.)
- after Ermengarde: Hugo Low {low, opportunity: a private word may buy what the open table cannot}->None; Yusra Low {low, opportunity: the lady's refusal to pay on a sword and a fever is the number yusra came for, and silence is still the cheapest way to hear it}->None => BackToPlayer
  - Ermengarde changes: Garreth's refusal to produce Aimery or a token forces her to stop demanding proof and start buying time to find another way to verify ,  the sword and the fever are all she will get. (now cornered but steady; wants: the same, Aimery back alive, but now she must learn whether he lives without paying blind)
  - Hugo changes: Garreth's refusal to bring proof and Ermengarde's demand for a sworn witness show the haggling will run long and draw eyes; Hugo moves to test the sellsword's price and silence before the hall fills. (now cold, cornered; wants: the same, learn what Garreth knows of Derthert's intent and whether the castellan is named, but now also to keep the boy's return from being bought in a way that exposes him.)

**Beat 4**
- dramaturge: progress: <Ermengarde has shifted from demanding proof to specifying exactly what proof she will accept, and Garreth has revealed Aimery's fever, a weakness that puts time pressure on him> | repeating: <Garreth: insisting on payment without providing the proof Ermengarde demands | Ermengarde: refusing payment without proof> | untapped: <Hugo's silence while his lover negotiates away money the treasury doesn't have, and the boy whose return threatens his offer> | move: <event 1>
- after Garreth: Ermengarde Urgent {low ,  duty, because the count's business cannot wait on a horse trader's haggling} (alarmed suspicion); Hugo Low {high ,  opportunity: the rider may be the answer to what he came to learn, and the danger of it arriving in the open} [to]; Yusra Low {low ,  opportunity: the rider may show her more about this castle's debts than any answer ermengarde gives}->None => Ermengarde cuts off Hugo
  - Ermengarde changes: The Count's rider calling for the castellan, not for her, shows her that Hugo's name now carries the castle's business ,  and that a summons she cannot hear may be about Aimery, or about her. (now pricked by a new fear; wants: the same, Aimery back alive, but now she must hear what Derthert's man wants before Garreth's demand can be answered)
  - Hugo changes: Derthert's colours at his own gate, calling his name, turns the burned letter from a dead choice into a live threat ,  the count's man may carry the very question Hugo came here to ask. (now cold alarm; wants: the same, learn what Garreth knows of Derthert's intent and whether the castellan is named ,  but now first to keep the count's rider away from Garreth and Ermengarde until he knows what the man carries.)
  - Yusra changes: Derthert's rider calling the castellan tells her the count's hand is already in this castle, so the ransom may be a levy in disguise and her house's loan to Hugo a worse risk than she judged. (now quickened interest; wants: same, learn whether Ermengarde can pay the ransom, or whether this castle becomes a debt against future profit ,  now weighed against what Derthert's man is doing here)
- Ermengarde leaves the scene
- Hugo leaves the scene
- after Ermengarde: Yusra Low {low ,  opportunity: the rider may reveal what derthert knows, and that is worth more than any answer ermengarde gives tonight}->None (quickened interest) => BackToPlayer
  - Yusra changes: Derthert's rider at the gate while Garreth's demand hangs unanswered ,  the letter she read last month is no longer a curiosity but a live wire, and she now sees this castle as a place where two debts are about to collide. (now cold alarm; wants: same, learn whether Ermengarde can pay the ransom, but now first learn what Derthert's man wants here and whether Hugo's errand touches the letter)

**Beat 5**
- dramaturge: progress: <Ermengarde's negotiation is interrupted; she must now divide attention between Garreth's ransom demand and Derthert's rider, and Hugo must leave the room> | repeating: <none> | untapped: <Hugo's secret offer from Derthert collides with Derthert's rider arriving now> | move: <none>
- after Garreth: Yusra Low {low, opportunity: the rider's errand may price the castle's fate before she must ask for it}->None => Silence
  - Yusra changes: Garreth's line that his camp lies between Derthert's levies and the gate shows the Count's rider is not a rescue but a second creditor at her door, and the letter she read now reads as a price already being named. (now cold alarm; wants: same, learn whether Ermengarde can pay the ransom, but now first learn what the Count's man wants here and whether Hugo's errand touches the letter)

**Beat 6**
- dramaturge: progress: <Ermengarde now must hear Derthert's rider before answering Garreth's demand; Garreth has introduced the threat of Derthert's approaching levies as pressure> | repeating: <Garreth: threatening with Derthert's approach when Ermengarde has already shifted focus to the rider | Ermengarde: restating she will not pay without proof when she has already ordered Hugo to the rider> | untapped: <Hugo must choose whether to keep Derthert's rider from Garreth or obey Ermengarde's order to go> | move: <event 4>
- after Garreth: Yusra Low {low, opportunity: the torn shutter and the rider give cover to watch the yard without seeming to}->None => Silence

**Beat 7**
- dramaturge: progress: <Garreth has offered a compromise (witness at dawn) that answers Ermengarde's demand for proof, shifting from impasse to a potential path forward> | repeating: <none> | untapped: <Hugo must choose now whether to go down and control what the Count's rider says, or stay and guard what Garreth might learn> | move: <none>
  - keeper: Garreth's line, contradiction: Garreth already offered to receive her witness at first light and promised proof before midday; now he demands the coin tonight or he marches at dawn ,  the same demand for four thousand denars, unanswered, pressed again with a new deadline, and the threat of marching with Aimery contradicts his own stated refusal to move a fevered prisoner.; written again
- after Garreth: Yusra Low {low, interest ,  the rider's business may touch the letter she read, but the lady's answer is the thing that pays}->None => Silence

**Beat 8**
- dramaturge: progress: <Garreth has offered a compromise (send a witness at first light) that answers Ermengarde's demand for proof, shifting from impasse to a possible path forward; he has also introduced urgency by linking the ransom to Count Derthert's approaching forces> | repeating: <none> | untapped: <Hugo must choose between going down to face Derthert's rider (and whatever it means for his secret offer) or staying to control what Garreth and Ermengarde learn> | move: <none>
- after Garreth: Yusra Low {low, opportunity: the rider's errand may bear on the letter she read, and the lady's answer on the three thousand will show what the house can bear}->None => Silence

**Beat 9**
- dramaturge: progress: Garreth has lowered his demand to three thousand now and the rest on delivery, shifting from full payment to partial, and offered a compromise on proof (witness at dawn instead of Aimery at the gate). Ermengarde now has a concrete offer she can answer, but the Count's rider below has created a new pressure, she must decide whether to settle with Garreth before hearing Derthert's news, or risk losing the chance. | repeating: none | untapped: Hugo's secret letter to Derthert's steward and what the Count's rider might know about it, if the rider names Hugo or carries a response, the castellan's betrayal becomes visible and the power in the room shatters | move: none
- after Garreth: Yusra Low {low, opportunity: the rider's arrival may show whether hugo's letter bore fruit, but speaking now would spend the silence she needs}->None => Silence

**Beat 10**
- dramaturge: progress: <Garreth has dropped his demand from 4000 to 3000 now with the rest on delivery, and offered to send proof at first light, but Ermengarde has not answered and cannot answer until she hears what Derthert's rider brings> | repeating: <Garreth: pressing for an answer when Ermengarde has already signaled she must wait for the rider's news | Ermengarde: holding silence when she has already stated her terms> | untapped: <Hugo must choose now whether to go down and intercept the rider before Garreth or Ermengarde hear what Derthert wants> | move: <event 2>
- after Garreth: Yusra Low {low, opportunity: garreth has named her as the one to carry the money, which puts her inside his camp and near his papers}->None [about] (calculating) => Silence

**Who each character became**
- Ermengarde: came wanting ""; leaves feeling pricked by a new fear, wanting "the same, Aimery back alive, but now she must hear what Derthert's man wants before Garreth's demand can be answered", hiding "the treasury holds barely 1500 denars; Hugo and I have been lovers since last winter". Bond: Hugo: understands yes, forgives yes, loves yes, trusts yes.
  - beat 3 (reevaluation): Garreth's refusal to bring Aimery to the gate turns a fever from a bargaining point into a threat to her son's life, and she now reads the whole demand as extortion under duress.
  - beat 3 (tactic): Garreth's refusal to produce Aimery or a token forces her to stop demanding proof and start buying time to find another way to verify ,  the sword and the fever are all she will get.
  - beat 4 (reevaluation): The Count's rider calling for the castellan, not for her, shows her that Hugo's name now carries the castle's business ,  and that a summons she cannot hear may be about Aimery, or about her.
- Hugo: came wanting "You want to know what Garreth has heard in Count Derthert's camp, whether the count means to ransom Lord Aimery or let him rot, and whether anyone whispers that the castellan might profit from the heir's long absence."; leaves feeling cold alarm, wanting "the same, learn what Garreth knows of Derthert's intent and whether the castellan is named ,  but now first to keep the count's rider away from Garreth and Ermengarde until he knows what the man carries.", hiding "that the count's colours at his gate frighten him more than Garreth's demand does". Bond: Ermengarde: understands partly, forgives yes, loves yes, trusts no.
  - beat 1 (reevaluation): Garreth names a living son and a price, so the heir is no longer absent but a lever in the room.
  - beat 3 (reevaluation): Garreth's refusal to bring the fevered boy to the gate tells Hugo the man means to hold him until paid, so the ransom will not resolve itself and the count's offer grows nearer.
  - beat 3 (tactic): Garreth's refusal to bring proof and Ermengarde's demand for a sworn witness show the haggling will run long and draw eyes; Hugo moves to test the sellsword's price and silence before the hall fills.
  - beat 4 (reevaluation): Derthert's colours at his own gate, calling his name, turns the burned letter from a dead choice into a live threat ,  the count's man may carry the very question Hugo came here to ask.
- Yusra: came wanting "You have seen the household's grain stores and know they will not last the winter at the current rate, not with Count Derthert's levies so close and hungry men on the roads; you need to know whether Lady Ermengarde can pay the ransom her son will demand, or whether this castle will become another debt your house must write against future profit."; leaves feeling sharpened attention, wanting "same, learn whether Ermengarde can pay the ransom, and now whether the Count's rider is here for Hugo's letter", hiding "the letter from Hugo to Derthert's steward, read before it went on". Bond: Ermengarde: understands partly, forgives partly, loves no, trusts no.
  - beat 4 (reevaluation): Derthert's rider calling the castellan tells her the count's hand is already in this castle, so the ransom may be a levy in disguise and her house's loan to Hugo a worse risk than she judged.
  - beat 4 (reevaluation): Derthert's rider at the gate while Garreth's demand hangs unanswered ,  the letter she read last month is no longer a curiosity but a live wire, and she now sees this castle as a place where two debts are about to collide.
  - beat 5 (reevaluation): Garreth's line that his camp lies between Derthert's levies and the gate shows the Count's rider is not a rescue but a second creditor at her door, and the letter she read now reads as a price already being named.

**What each carries away (day 100; the dossier grows from meeting to meeting)**
- Ermengarde:
  - event, day 100: Garreth came to ransom Aimery for four thousand denars, then three thousand now and the rest on delivery, but brought only the sword I knew and word of a fever I cannot see.
  - event, day 100: A rider in Count Derthert's colours came to the yard below and called for Hugo, not for me.
  - event, day 100: Garreth offered to let my witness see Aimery at dawn in his camp, and named Yusra to bring the three thousand denars.
  - changed, day 100: The Count's summons was for Hugo, not for me, and I do not know what it means, whether Derthert moves against the free company or against something else, or whether he knows of Aimery. I must hear what the rider wants before I can answer Garreth's demand, and I must find a way to raise three thousand denars when the treasury holds half that.
  - bond: Hugo: understands yes, forgives yes, loves yes, trusts yes | Yusra: understands partly, forgives yes, loves no, trusts partly | Garreth: understands partly, forgives no, loves no, trusts no
  - unsettled: whether Garreth will accept three thousand now and keep Aimery alive until I can raise the rest
  - unsettled: what Count Derthert's rider wants and whether it concerns Aimery
  - unsettled: whether Yusra will carry the denars to Garreth's camp at dawn
  - unsettled: how to raise three thousand denars when the treasury holds fifteen hundred
  - still hidden: The treasury holds barely 1500 denars.
  - still hidden: Hugo and you have been lovers since last winter. Nobody knows; a widow's affair with her castellan would shame you before your vassals.
- Hugo:
  - event, day 100: Garreth demanded four thousand denars for Aimery's return, then lowered it to three thousand now and the rest on delivery when Ermengarde refused to pay without proof. | A rider in Count Derthert's colours arrived at the gate calling for me while we haggled. | Garreth named Yusra to bring the ransom at dawn and promised Aimery delivered before the Count's outriders reach his camp.
  - changed, day 100: The burned letter is no longer a dead choice but a live threat at my gate, and Garreth's refusal to bring the boy forward tells me he means to hold him as a lever until paid.
  - bond: Ermengarde: understands partly, forgives yes, loves yes, trusts no | Yusra: understands no, forgives no, loves no, trusts no | Garreth: understands no, forgives no, loves no, trusts no
  - unsettled: what Derthert's rider carries and whether the count has named me castellan in the heir's absence
  - unsettled: whether Garreth knows of Derthert's offer and means to use it against me
  - unsettled: what Garreth will do if the ransom is refused or delayed
  - unsettled: whether Ermengarde will accept his terms or demand the witness first
  - unsettled: how to raise three thousand denars by dawn without revealing the treasury stands at fifteen hundred
  - still hidden: A month ago Count Derthert's steward offered you this castle in your own name if the heir does not come home. You burned the letter and sent no refusal.
  - still hidden: Ermengarde and you have been lovers since last winter. Nobody knows.
  - still hidden: The treasury holds only fifteen hundred denars, half what Garreth demands by dawn.
- Yusra:
  - event, day 100: Garreth demanded four thousand denars for Aimery's ransom, then lowered it to three thousand now and the rest on delivery when Ermengarde refused to pay without proof of life.
  - event, day 100: A rider in Count Derthert's colours arrived and called for the castellan while Garreth and Ermengarde negotiated.
  - event, day 100: Garreth named me to carry three thousand denars to his camp at dawn, saying he would deliver Aimery before the Count's outriders reached his sentries.
  - changed, day 100: The Count's rider calling for Hugo while Garreth's demand hangs unanswered has turned the letter I read last month from a curiosity into a live wire, this castle now holds two debts about to collide, and my house's loan to Hugo looks worse with each passing moment.
  - bond: Ermengarde: understands partly, forgives partly, loves no, trusts no | Hugo: understands partly, forgives no, loves no, trusts no | Garreth: understands partly, forgives no, loves no, trusts no
  - unsettled: whether Ermengarde can raise three thousand denars by dawn
  - unsettled: whether the Count's rider has come for Hugo's letter
  - unsettled: whether Garreth will truly deliver Aimery alive
  - unsettled: what price the Count will name for whatever Hugo asked in that letter
  - unsettled: whether my house's six hundred denars to Hugo can be recovered before this castle's debts consume it
  - still hidden: A letter from Hugo to Count Derthert's steward passed through your courier last month, and you read it.
- Garreth:
  - event, day 100: I offered Ermengarde proof of Aimery's fever at dawn and reduced the ransom to three thousand denars now with the rest on his return, naming Yusra to bring the payment.
  - changed, day 100: I have shown her I will bend on price and proof both, which she will remember.
  - bond: toward Ermengarde: understands partly, forgives no, loves no, trusts no
  - unsettled: whether Ermengarde will accept three thousand now and the rest on delivery
  - unsettled: whether Ermengarde will send her witness to my camp at dawn
  - unsettled: what news the Count's rider brings that may change the ground between us
  - told to Ermengarde and Hugo and Yusra on day 100: Aimery took a fever in your camp two days ago and is worse each night.

