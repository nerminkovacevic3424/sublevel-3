from story import *
for row in """D_Crew|Last shift, drift seven|I tapped three times. The pipe answered three times. I thought it was the boys above us until I heard my own cough come back. We have to get upstairs and pull the plug before they send anyone else. / Leon
D_Drill|Bore log 902 m|We cut into the old settling pond. Yellow water right up to our belts. Petrov's fingers swelled until I had to cut his gloves off. / Dynamite in camp. Get the fan running before you blast the rockfall.
D_Soldier|Advance patrol, torn pocket map|Night vision lets you move without a lamp. Watch the batteries. We lost our point man to a miner crawling through a gap I couldn't fit my pack through. Krall followed us down from the ward. I can still hear his keys.
IncidentReport|Officer Bell, field report|The injured are attacking anyone who comes close. Some crawl. Sound carries over steel and water. Crouch, kill the light, stay off the grating. / One of the miners stops when you look right at him. Keep him in sight. Locked doors hold. The reader in security still works.
L0_Miner|Night shift tally|Six of us reached the gate. Petrov turned around and went right back into the flood. I thought he'd dropped his lamp. Then he got on his hands and knees and came after me. / Walk soft. They hear you first.
L0_Police|Bell's notebook|Two units on site. Three miners on the shoulder. They put their hands up when I asked. I got close enough to see the skin splitting along their knuckles. / I dropped my pistol by the car getting Collins out.
L0_Radio|Grease pencil on the dash|Tunnel rescue 96.6. Adjust by hand if it drifts. Dispatch keeps getting the same call from below the pumps.
L1_Letter|Rescue Six, vehicle manifest|Vega, Shaw, Patel, Evans, King, Torres. / Collect the night crew at the cage. Link up with Ruiz and his advance patrol. Six places on the bench. Bring the injured up first. We'll walk.
L1_Notice|Potable water notice|Do not use the taps. The wash line draws from the settling pond when the lower pumps lose pressure. Someone removed the blanking plate again. / Maintenance
L2_Morgue|Intake 09|Collins, County Police. No pulse at the gate. Started breathing in the van. The swelling under the skin has spread to both eyes. Bell refused to leave him here alone.
L2_Names|Emergency admissions|Vera Kossa, cutter. Ilya Renko, loader. Collins and Bell, County Police. Ruiz, Army. / Every one of them went through the wash station. All five have the same dark streaks running up their arms.
L2_Records|Broken tank|We put the worst cases in cooling tanks to buy them time. Number nine got out. There was a police badge in the bottom of the tank and somebody had written HELP backwards in the condensation.
L2_Survey|Surveyor's carbon copy|The first drift runs under a sealed industrial settling pond. Do not extend the bore past 900 metres. / In blue pencil along the margin, someone has signed off on another twelve.
L3_Letter|Under the pump desk|Ruiz went down to cut the automatic distress call. There's a surface elevator on Sublevel 6, behind three overrides. It's slow and loud. If you get there before me, take it. / Bell
L3_Okafor|Okafor's work glove|The emergency bypass fed pit water into the showers. We washed the whole rescue detail in it. I turned the valve myself. I thought I was helping.
L3_PumpLog|Pump station log|02.03  Sump alarm. / 02.07  Wash line pressure restored on bypass. / 02.12  Rescue call latched. / 02.16  Reset failed. Drain the hall from pump control. Isolate the electricity before entering the water.
L4_Final|Unsent message|County has a second convoy on the road. Once the signal drops they'll wait for confirmation. Get up there and tell them what happened. Say our names if that's what it takes. / Bell
L4_Journal|Relay maintenance slip|The transmitter stores the last twelve seconds before loss of contact. Normally it repeats until a crew checks in. The flood took out the receiver. We've been answering a recording.
L4_Order|Relay lock mnemonic|The panel came from the medical wing. Press the symbols in assessment order. / EYES / LUNGS / TONGUE / SPINE / HEART / Get one wrong and it resets.
L4_Protocol|Relay shutdown procedure|Release all three overrides in the WEST, EAST and SOUTH wings. This disconnects the emergency transmitter and frees the surface elevator. / Call from the south console. Allow 75 seconds. The alarm draws everyone on this level.
L4_Tom|Ruiz, back of a field dressing|Vega, I watched the whole patrol turn. I locked myself in before I could hurt anyone. My hand won't close around the last switch. / Get all three. Tell dispatch to turn that convoy around. / You still owe me a watch battery.
ShiftLog|Shift handover|Emergency lighting only. Start the generator in maintenance. The security office card is on the storage room table. Keep the door locked after you. / Ruth
TornPage|Torn duty sheet|I recognize the boots above the ceiling. I put that loose heel on Petrov's left one last week. / Keep your lamp low.
W_Dan|Triage reservation|VEGA, Army rescue, inbound on truck six. Bed reserved by advance patrol. / Found alone at intake. Personal effects and weapons sent to reception. No wash recorded. / Quarantine until cleared.
W_Warden|County Police, Sgt. Krall|Assigned to the ward with the master keys. Last seen holding the wash room door while the others got out. His armor stopped everything we fired. Don't try to fight him. Hide until the keys fade.
W_Rules|Ward instructions|Match the three charts to the beds. The clips release the office lock. Keep the injured away from the taps. / When you hear Krall's keys, find a locker and hold your breath. He checks some of them. He never checks them all.""".splitlines():
 n,t,b=row.split('|');f='Settings/Notes/Note_'+n+'.asset'
 save(f,read(f).split('  title:')[0]+'  title: '+q(t)+'\n  body: '+q(b.replace(' / ','\n\n'))+'\n')
for n in ['L1_Workshop','W_Cell']:
 f='Settings/Notes/Note_'+n+'.asset';save(f,read(f).replace('then TOM','then LEON').replace('The Warden','Officer Krall'))

