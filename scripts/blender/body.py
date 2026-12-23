"""Tailored forms in joint-local coordinates (Y up, front -Z).

Each section is height, half-width, half-depth, and optional depth offset.
Closed quad loops keep editable garment edges; the joint overlaps are deliberate.
"""
from math import cos, sin, pi, exp


def bell(x):
    return exp(-x*x)


def signed_power(x, e):
    return abs(x)**e if x >= 0 else -abs(x)**e


def build(mesh):
    def shell(name, pattern, shape=None, exponent=1, n=36):
        points, faces = [], []
        for j, section in enumerate(pattern):
            y, w, d, *offset = section
            for i in range(n):
                a = 2*pi*i/n
                x = w*signed_power(cos(a), exponent)
                z = d*signed_power(sin(a), exponent) + sum(offset)
                points.append(shape(x,y,z,a) if shape else (x,y,z))
                if j:
                    k = j*n+i
                    h = j*n+(i+1)%n
                    faces.append((k-n,h-n,h,k))
        faces.append(tuple(reversed(range(n))))
        last = len(points)-n
        faces.append(tuple(range(last,last+n)))
        mesh(name, points, faces)

    for female in [False, True]:
        prefix = 'Female' if female else 'Male'

        def torso(x,y,z,a):
            # Sloping shoulders transition into a raised nape. Bias the front
            # armhole towards the chest and leave the centre clear for lapels.
            side = abs(cos(a))
            front = max(0,-sin(a))
            top = bell((y-.64)/.083)
            y += top*(.022*side - .038*front**3)
            z += .018*side**2*top
            bust = bell((y-(.445 if female else .5))/.087)
            z -= front*bust*bell((abs(x)-.105)/.075)*(.018 if female else .008)
            # Long tension folds from the underarm and two diagonal tucks
            # towards the sash. Keep ridges shallow enough for overcoats.
            fold = bell((abs(x)-(.042+.34*y))/.024)*bell((y-.35)/.15)
            tuck = bell((y-.226-.22*x)/.023) - .55*bell((y-.193-.22*x)/.018)
            z += .014*fold*front - .009*tuck*sin(a)
            # Broad shoulder arc, a continuous taper into the high waist,
            # then a short, shaped hem above the upper thigh.
            waist = bell((y-.211)/.139)
            x *= 1-(.115 if female else .083)*waist
            x *= 1+(.012 if female else .045)*bell((y-.525)/.097)
            z *= 1-.052*waist
            z += .009*front*bell((y-.395-.20*abs(x))/.023)*bell((abs(x)-.136)/.10)
            y += (.009*sin(3*a+.45)+.022*side**3)*bell((y+.04)/.068)
            return x,y,z

        shell(prefix+'Torso',[
            (.737,.096,.099),(.70,.126,.118),(.664,.186,.129),
            (.625,.276,.145),(.604,.307,.155),(.578,.309,.157),
            (.544,.299,.169),(.506,.288,.178),(.47,.279,.184),
            (.44,.27,.183),(.413,.266,.18),(.39,.254,.168),
            (.36,.242,.164),(.326,.227,.157),(.30,.222,.154),
            (.276,.218,.148),(.255,.219,.15),(.23,.222,.149),
            (.212,.224,.154),(.196,.219,.15),(.17,.23,.16),
            (.12,.235,.163),(.065,.247,.171),(.028,.256,.18),
            (-.008,.268,.185),(-.035,.274,.189),(-.056,.278,.19),
            (-.063,.277,.19),(-.066,.264,.182)],torso,.93,48)

        def sleeve(x,y,z,a):
            # An oblique compression fold separates the deltoid and sleeve.
            t = bell((y+.147)/.075)
            ripple = .009*t*sin(3*a+14*y)
            taper = 1-(.10 if female else .044)*t
            return (x*taper+ripple*cos(a), y+.027*t*sin(a+.4),z*taper+ripple*sin(a))

        shell(prefix+'Sleeve',[
            (.065,.023,.026),(.055,.063,.057),(.035,.095,.09),
            (.016,.11,.104),(-.021,.115,.114),(-.078,.116,.112),
            (-.104,.111,.109),(-.12,.116,.117),(-.133,.113,.114),
            (-.15,.103,.105),(-.18,.104,.104),(-.21,.107,.105),
            (-.245,.117,.114),(-.269,.127,.129),(-.305,.131,.132),
            (-.312,.123,.124)],sleeve,.93)

        def trouser(x,y,z,a):
            # Pressed front crease and fabric bunching just above the knee.
            z -= .008*bell(x/.018)*max(0,-sin(a))*bell((y+.21)/.16)
            y += .027*bell((y+.308)/.065)*cos(a*2-.85)
            # Tension creases gather above the boot instead of a tube-like calf.
            r = 1+.085*bell((y+.328+.22*x)/.017)-.055*bell((y+.305+.22*x)/.014)
            quad = bell((y+.135)/.12)
            x *= 1+(.035 if female else .061)*quad
            z -= .008*max(0,-sin(a))*quad
            return x*r,y,z*r

        shell(prefix+'Thigh',[
            (.034,.135,.136),(-.024,.147,.151),
            (-.082,.155 if female else .145,.153,.005),
            (-.14,.147 if female else .139,.146,-.002),
            (-.192,.133,.134,-.006),(-.244,.119,.121,-.008),
            (-.271,.113,.117,-.008),(-.294,.119,.119,-.007),
            (-.307,.111,.112,-.006),(-.324,.115,.114,-.007),
            (-.352,.101,.104,-.008),(-.397,.094,.095,-.006),
            (-.427,.081,.081),(-.454,.070,.070),(-.478,.054,.056),
            (-.489,.037,.049)],trouser,.95)

    def drape(x,y,z,a):
        # A bias-cut cowl with a continuous rolled upper edge and staggered pleats.
        wave = .013*cos(2*a+.35)+.018*sin(a)
        return x,y+wave*(.5+4*(.73-y)),z+.011*cos(4*a+12*y)

    shell('ShirtScarf',[
        (.716,.099,.114),(.721,.146,.146),(.712,.178,.183),
        (.694,.185,.2),(.679,.176,.188),(.672,.19,.209),
        (.66,.206,.223),(.638,.21,.226),(.628,.205,.22),
        (.617,.194,.216),(.61,.214,.226),(.591,.245,.223),
        (.568,.259,.21),(.55,.254,.206),(.532,.213,.192),
        (.51,.173,.178)],drape,.92,48)

    shell('Bracer',[
        (-.238,.071,.079),(-.263,.089,.082),(-.304,.093,.092),
        (-.339,.091,.094),(-.379,.084,.086),(-.418,.072,.075),
        (-.45,.065,.065),(-.479,.062,.063),(-.508,.063,.061)],exponent=.86)

    def shin(x,y,z,a):
        # Tension below the knee and a bias fold into a close-fitting ankle.
        crest = .007*bell(x/.022)*max(0,-sin(a))*bell((y+.13)/.084)
        line = y+.226+.22*x+.008*sin(a)
        cuff = .007*bell(line/.014)-.003*bell((line+.018)/.010)
        return x+cuff*cos(a),y,z+1.2*cuff*sin(a)-crest

    shell('BootShin',[
        (.048,.096,.106),(.012,.101,.113),(-.024,.101,.109,.003),
        (-.061,.092,.095,.011),(-.091,.096,.099,.016),
        (-.133,.094,.101,.022),(-.175,.084,.092,.023),
        (-.204,.076,.078,.017),(-.218,.073,.077,.015),
        (-.226,.072,.076,.013),(-.235,.07,.075,.011),(-.246,.069,.074,.009),
        (-.261,.074,.078,.005),(-.271,.067,.071),
        (-.285,.07,.076),(-.315,.063,.068)],shin,.90)

    def instep(x,y,z,a):
        toe=max(0,-sin(a))
        # Taper into the toe box, with a low rocker below and a raised instep.
        ridge = .007*toe*bell((y+.048)/.026)
        return x*(1+.05*toe-.16*toe**4),y+.013*toe**3+ridge,z-.018*toe**3

    shell('BootFoot',[
        (.047,.066,.072),(.015,.069,.078),(-.019,.075,.086,-.005),
        (-.046,.082,.108,-.024),(-.058,.086,.142,-.055),
        (-.069,.093,.169,-.08),(-.09,.096,.177,-.083),
        (-.111,.096,.178,-.083)],instep,.79)
    shell('BootSole',[
        (-.099,.099,.179,-.083),(-.104,.102,.183,-.083),
        (-.115,.102,.183,-.083),(-.12,.099,.18,-.083)],instep,.78)

    # Ribbed V inset, sitting between the robe's crossover lapels.
    shell('Throat',[
        (.797,.057,.054),(.751,.073,.077,-.018),(.716,.114,.135,-.04),(.666,.119,.139,-.054),
        (.628,.115,.135,-.063),(.59,.097,.119,-.066),
        (.552,.078,.095,-.097),(.51,.048,.06,-.137),
        (.468,.022,.025,-.173),(.454,.008,.012,-.184)])

    # Keep the horn seats and forehead jewel fixed. Below the sockets the
    # long mask has a projecting keel and broad mandible, the short mask a
    # fine bridge with a small upturned tip and swept cheek arches.
    def bone(x,y,z,a):
        front=max(0,-sin(a))
        u=abs(x)
        if female:
            bridge=.023*bell(x/.021)*bell((y+.046)/.081)
            tip=.019*bell(x/.024)*bell((y+.081)/.019)
            brow=.013*bell((y-.045-.37*u)/.020)
            cheek=.012*bell((u-.096)/.042)*bell((y+.069)/.035)
            groove=.013*bell((u+.46*y-.102)/.011)*bell((y+.1)/.059)
        else:
            bridge=.034*bell(x/.037)*bell((y+.056)/.109)
            tip=.026*bell(x/.039)*bell((y+.108)/.03)
            brow=.022*bell((y-.049-.25*u)/.025)
            cheek=.012*bell((u-.102)/.058)*bell((y+.091)/.044)
            groove=.017*bell((u+.31*y-.091)/.014)*bell((y+.151)/.097)
        socket=.029*bell((u-.103)/.072)*bell((y-.008)/.044)
        return x,y,z+front*(groove+socket-bridge-tip-brow-cheek)

    for female in [False,True]:
        sections=[]
        for i in range(65):
            t=i/64
            y=.241-(.492 if female else .557)*t
            width=(.224 if female else .244)*(1-(1-t)**11)**.5*(1-t**1.96)**1.38
            width*=1+.13*bell((t-.24)/.108)
            depth=.147*(1-(1-t)**9)**.5*(1-t**3)**1.1
            if female:
                width*=1+.15*bell((y+.065)/.042)-.055*bell((y+.129)/.028)
                width+=.014*bell((y+.197)/.041)*(1-t**28)
                reach=.115*t**2.8+.016*bell((y+.215)/.036)
            else:
                width+=.038*bell((y+.218)/.078)*(1-t**26)
                width+=.016*bell((y+.269)/.042)*(1-t**32)
                reach=.144*t**2.8+.011*bell((y+.23)/.055)
            sections.append((y,max(.002,width),max(.002,depth),-reach))
        shell(('Female' if female else 'Male')+'Mask',sections,bone,.94,80)

    # The lid meets the inner corner at a low point, with a high swept
    # outer canthus. Both ends taper to an ink point after the rig tilts the socket.
    def socket(x,y,z,a):
        tip=abs(x)/.111
        return x,y*(1-.54*tip)+.008*tip*tip,z
    shell('MaleSocket',[(.033,.012,.017),(.03,.063,.062),(.018,.098,.09),
        (.005,.111,.10),(-.012,.092,.09),(-.022,.061,.061),(-.027,.014,.015)],socket)
    shell('FemaleSocket',[(.044,.011,.013),(.033,.070,.067),(.016,.108,.092),
        (.004,.119,.1),(-.013,.095,.09),(-.024,.064,.063),(-.033,.012,.015)],socket)
