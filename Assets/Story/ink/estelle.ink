# title: Estelle
EXTERNAL get_depression()
EXTERNAL get_conscience()
EXTERNAL get_love()
EXTERNAL get_flag(key)

-> start

// TODO: make previous level interactive about how tired you are
// record results of this level's choices if any were significant
== start
~ temp depression = get_depression()
~ temp conscience = get_conscience()
~ temp love = get_love()
~ temp has_slept = get_flag("has_slept")
It's Science. You're exhausted, your head aches and you want to collapse onto the table. You {has_slept: hardly slept last night. | didn't sleep last night.} Mr Nealen is pointing enthusiastically at things on the board and literally no-one cares.
In the seat in front of you, a girl with explosive ginger curls has folded her worksheet into a plane. Screwing up her pretty face, she throws the plane in the air. It loops, hits the wall, then falters and lands, battered on your table.
// Choices tagged #requires stay visible; the game crosses them out when the stat check fails.
*[Toss it back #requires: depression < 0.5] -> toss
*[Unfold the battered thing #requires: depression < 0.5] -> unfold
*[Looking at her you feel something stirring in you. You want to talk to her #requires: love > 0.2 #requires: depression < 0.5] -> talk
*[Close your eyes. You're too tired for this] -> close_eyes

=toss
You toss it back and it hits her on the elbow.
"Ow!" she shouts and gets up. "Sir - Alex threw a paper plane at me!"
Mr Nealen frowns and his eyes land on you. "Alex - that's a warning. Absolutely unacceptable behaviour."
The class goes on as if nothing had happened, everyone talking over him. -> DONE

=unfold
You unfold the battered thing. Estelle hasn't answered any of the questions, but she's doodled hearts in bright pink highlighter.
*"Nice hearts"
"Give it back," she says.
**[Give it back] You pass it back and she turns away. -> END
**[Keep it] You put it in your bag. She glares. 
"You're worse than Tommy."
-> END

=talk
Looking at her, you feel something stirring in you. You want to talk to her. But what do you say?
*[Tell her you didn't sleep all last night] "I didn't sleep all last night," you tell her. "I just stayed up."
She narrows her eyes. "Yeah right. Your parents wouldn't let you do that."
    **[(Lie) Your parents are cool]
    She shrugs. "Whatever." -> DONE
    **[They didn't know]"They didn't know."
She shrugs. "Whatever." -> DONE
*[Tell her this class is pointless] "This class is so pointless. We don't need to know any of this."
She looks at you as if shocked an armchair just learned to speak.
"Yeah," she says. "Literally." -> DONE

=close_eyes
You close your eyes and your head sinks down onto the table. You're too tired for this. Just a few minutes sleep. If only you had a pillow. -> DONE