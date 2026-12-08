# Class 12 Chemistry - Quick Notes

Short revision notes for the whole Class 12 syllabus (NCERT style). Replace this file (study.md in the mod folder) with your own notes any time. Scroll with your finger; the cross at the top right closes the page.

---

## 1. Solutions

### Ways to say concentration
- Mass percent = (mass of solute / mass of solution) x 100
- ppm = (parts of solute / total parts) x 10^6
- Mole fraction: x1 = n1 / (n1 + n2); all mole fractions add up to 1
- Molarity M = moles of solute / litres of solution (changes with temperature)
- Molality m = moles of solute / kg of solvent (does NOT change with temperature)

### Henry's law
- The partial pressure of a gas over a liquid is p = KH x (x = mole fraction of the gas in the liquid)
- Higher KH means lower solubility. Gas solubility falls as temperature rises.

### Raoult's law
- For a volatile liquid: p1 = x1 p1(pure)
- For two volatile liquids: total p = x1 p1(pure) + x2 p2(pure)
- For a non-volatile solute: relative lowering of vapour pressure = (p(pure) - p) / p(pure) = x2

### Ideal and non-ideal solutions
- Ideal: obeys Raoult's law, mixing enthalpy = 0 and mixing volume = 0 (n-hexane + n-heptane)
- Positive deviation: vapour pressure higher than expected, mixing enthalpy > 0, mixing volume > 0 (ethanol + acetone). A-B attraction is weaker than A-A and B-B.
- Negative deviation: vapour pressure lower, mixing enthalpy < 0, mixing volume < 0 (chloroform + acetone, nitric acid + water). A-B attraction is stronger.
- Azeotropes cannot be separated by fractional distillation. Positive deviation gives a minimum-boiling azeotrope (ethanol 95.5% + water). Negative deviation gives a maximum-boiling azeotrope (nitric acid 68% + water).

### Colligative properties (depend only on the number of solute particles)
- Relative lowering of vapour pressure = x2 = n2 / (n1 + n2)
- Elevation of boiling point: dTb = Kb m
- Depression of freezing point: dTf = Kf m
- Molar mass from these: M2 = (Kb x 1000 x w2) / (dTb x w1) with w in grams
- Osmotic pressure: Pi = C R T = (n / V) R T
- Water: Kb = 0.52 K kg/mol, Kf = 1.86 K kg/mol
- Isotonic solutions have the same osmotic pressure. Reverse osmosis (pressure larger than Pi) is used to desalinate sea water.

### van't Hoff factor i
- i = normal molar mass / observed molar mass = observed colligative property / calculated one
- Dissociation: i = 1 + (n - 1) alpha. Association: i = 1 + (1/n - 1) alpha.
- Use i in each formula, for example Pi = i C R T, dTb = i Kb m
- NaCl i is about 2, K2SO4 about 3, ethanoic acid dimer in benzene about 0.5

---

## 2. Electrochemistry

### Cells
- Galvanic cell turns chemical energy into electrical energy. Anode: oxidation (negative). Cathode: reduction (positive).
- Electrolytic cell: the reverse. Anode is positive, cathode is negative.
- E(cell) = E(cathode) - E(anode), using standard reduction potentials. The standard hydrogen electrode is 0.00 V.
- A spontaneous reaction has E(cell) > 0.

### Nernst equation
- E(cell) = E0(cell) - (0.059 / n) log Q at 298 K
- At equilibrium E = 0, so E0 = (0.059 / n) log K
- Delta G = - n F E, Delta G0 = - n F E0 = - R T ln K
- F = 96500 C/mol

### Conductance
- Resistance R, conductance G = 1/R (unit siemens, S)
- Conductivity kappa = G x (l / A), where l/A is the cell constant. Unit S/cm.
- Molar conductivity: Lambda m = kappa x 1000 / M (S cm2 mol-1, M in mol/L)
- Strong electrolytes: Lambda m = Lambda m0 - A sqrt(c) (Debye-Huckel-Onsager / Kohlrausch)
- Weak electrolytes do not reach a limit by extrapolation. Use Kohlrausch's law of independent migration of ions: Lambda m0 = (number of cations x lambda of cation) + (number of anions x lambda of anion)
- Degree of dissociation alpha = Lambda m / Lambda m0. Ka = c alpha squared / (1 - alpha).
- On dilution conductivity falls (fewer ions per cm3), molar conductivity rises.

### Electrolysis: Faraday's laws
- First law: mass deposited = Z I t, so m = (M / n F) x Q
- Second law: for the same charge, masses are in the ratio of their equivalent masses
- Products at electrodes depend on the potentials and on the concentration. Molten NaCl gives Na and Cl2. Aqueous NaCl gives H2 at the cathode and Cl2 at the anode.

### Batteries
- Dry cell (Leclanche): Zn anode, graphite rod cathode with MnO2 and NH4Cl. About 1.5 V. Not rechargeable.
- Mercury cell: Zn-Hg anode, HgO and carbon cathode, KOH paste. Constant 1.35 V. Used in watches.
- Lead storage battery: anode Pb, cathode PbO2, electrolyte 38% H2SO4. Discharge: Pb + PbO2 + 2H2SO4 gives 2PbSO4 + 2H2O. It is recharged by running the reaction backwards. About 12 V from 6 cells.
- Nickel-cadmium cell: Cd + 2Ni(OH)3 gives CdO + 2Ni(OH)2 + H2O. About 1.4 V. Rechargeable, long life.
- H2-O2 fuel cell: anode H2 + 2OH- gives 2H2O + 2e-. Cathode O2 + 2H2O + 4e- gives 4OH-. Overall 2H2 + O2 gives 2H2O. Efficiency about 70%, pollution free.

### Corrosion
- Rusting is an electrochemical process. At the anode Fe gives Fe2+ + 2e-. At the cathode O2 + 4H+ + 4e- gives 2H2O. Fe2+ is oxidised to Fe3+ and forms Fe2O3.xH2O (rust).
- Prevention: paint or oil, galvanisation (zinc coating), sacrificial anode (Mg, Zn), tin plating, alloying.

---

## 3. Chemical Kinetics

### Rate and order
- Rate of reaction = - d[R]/dt = + d[P]/dt (divided by the coefficients for a general reaction)
- Rate law: rate = k [A]^x [B]^y. Order = x + y, found only by experiment. It can be zero or a fraction.
- Molecularity: number of molecules colliding in an elementary step. It is a whole number (1, 2, rarely 3) and has no meaning for a complex reaction.
- Unit of k: (mol/L)^(1-n) s^-1. Zero order: mol L-1 s-1. First order: s-1. Second order: L mol-1 s-1.
- A complex reaction has a slow step called the rate determining step.

### Integrated rate laws
- Zero order: [A] = [A]0 - k t. Half life t1/2 = [A]0 / 2k. The plot of [A] against t is a straight line with slope -k.
- First order: k = (2.303 / t) log([A]0 / [A]). Half life t1/2 = 0.693 / k, independent of the starting concentration. The plot of ln[A] against t has slope -k.
- Pseudo first order: one reactant is in huge excess, so the rate looks first order. Examples: hydrolysis of ethyl acetate, inversion of cane sugar.
- Radioactive decay is first order.

### Temperature and catalysts
- Arrhenius equation: k = A e^(-Ea / R T)
- log k = log A - Ea / (2.303 R T). The plot of log k against 1/T has slope -Ea / 2.303 R.
- log (k2 / k1) = (Ea / 2.303 R) x (1/T1 - 1/T2)
- Rate roughly doubles for a 10 K rise because the fraction of molecules with energy of at least Ea increases.
- Collision theory: only collisions with enough energy and the right orientation react. k = P Z e^(-Ea / R T), where P is the steric (orientation) factor.
- A catalyst lowers Ea by giving another path. It does not change Delta H, or the equilibrium constant.

---

## 4. The d- and f-block elements

### d-block (transition) elements
- General configuration (n-1) d1 to d10, ns1 or ns2. Exceptions: Cr is 3d5 4s1 and Cu is 3d10 4s1.
- Zn, Cd and Hg have a full d10 shell, so they are not true transition elements. They have low melting points.
- Properties: high melting points (strong metallic bonding from unpaired d electrons, maximum near the middle of the series), variable oxidation states, coloured ions (d-d transitions), paramagnetism, catalytic activity, complex formation, interstitial compounds, alloys.
- Magnetic moment = sqrt(n (n + 2)) BM, where n is the number of unpaired electrons.
- Cu has a positive E0 (+0.34 V) because its atomisation enthalpy is high and its hydration enthalpy is not high enough to compensate.
- Mn shows every oxidation state from +2 to +7. Highest oxidation states are found in oxides and fluorides (+7 in Mn2O7 and KMnO4). Oxygen can form multiple bonds, so oxides reach higher states than fluorides.
- Mn2+ (3d5) and Fe3+ are especially stable. Co3+ is strongly oxidising in water.

### Potassium dichromate K2Cr2O7
- Made from chromite ore: 4FeCr2O4 + 8Na2CO3 + 7O2 gives 8Na2CrO4 + 2Fe2O3 + 8CO2. Then acidify, and react with KCl.
- Chromate (yellow) and dichromate (orange) change into each other with pH: 2CrO4(2-) + 2H+ goes to Cr2O7(2-) + H2O in acid, and back in alkali.
- Strong oxidiser in acid: Cr2O7(2-) + 14H+ + 6e- gives 2Cr3+ + 7H2O. It oxidises Fe2+ to Fe3+, I- to I2, and H2S to S.

### Potassium permanganate KMnO4
- Made by fusing MnO2 with KOH and an oxidiser (gives green K2MnO4), then electrolytic oxidation or acid disproportionation: 3MnO4(2-) + 4H+ gives 2MnO4(-) + MnO2 + 2H2O.
- In acid: MnO4(-) + 8H+ + 5e- gives Mn2+ + 4H2O. In neutral or weakly alkaline: MnO4(-) + 2H2O + 3e- gives MnO2 + 4OH-. In strong alkali it gives green manganate MnO4(2-).
- With oxalate: 2MnO4(-) + 5C2O4(2-) + 16H+ gives 2Mn2+ + 10CO2 + 8H2O. KMnO4 is its own indicator.

### f-block
- Lanthanoids (4f, Ce to Lu): common state +3. Ce also +4 (strong oxidant), Eu and Yb +2.
- Lanthanoid contraction: size falls steadily from La to Lu because 4f electrons shield poorly. Result: Zr and Hf have almost the same size and very similar properties; 4d and 5d elements are close in size; basic character of hydroxides falls from La to Lu.
- Misch metal (about 95% lanthanoids, 5% Fe with S, C, Ca, Al) is used in lighter flints and in Mg alloys.
- Actinoids (5f, Th to Lr): all radioactive; +3 common but they show wider oxidation states (+4 to +7) as 5f, 6d and 7s are close in energy. They are more reactive and the 5f electrons shield even less.

---

## 5. Coordination Compounds

### Basics
- Werner's theory: a metal has a primary valence (oxidation state, ionisable) and a secondary valence (coordination number, fixed by direction in space).
- Central atom/ion, ligands, coordination number, coordination sphere in [ ], counter ions outside.
- Ligands: unidentate (Cl-, NH3, H2O), didentate (ethane-1,2-diamine en, oxalate), polydentate (EDTA is hexadentate), ambidentate (NO2- bonds through N or O, SCN- through S or N).
- Chelate: a ring formed by a didentate or polydentate ligand. Chelates are more stable (chelate effect).
- Homoleptic: only one kind of ligand. Heteroleptic: more than one.

### Naming (IUPAC)
- Ligands first, alphabetical order, then the metal. Anionic ligands end in -o (chlorido, cyanido, oxalato). Neutral ligands: aqua, ammine, carbonyl, nitrosyl.
- Use di, tri, tetra for simple ligands; bis, tris for complex ones.
- Oxidation state of the metal in Roman numerals. If the complex is an anion, the metal name ends in -ate (ferrate, cuprate, argentate, aurate, plumbate, stannate).
- [Co(NH3)6]Cl3 is hexaamminecobalt(III) chloride. K4[Fe(CN)6] is potassium hexacyanidoferrate(II). [Pt(NH3)2Cl2] is diamminedichloridoplatinum(II).

### Isomerism
- Structural: ionisation ([Co(NH3)5Br]SO4 and [Co(NH3)5SO4]Br), linkage (NO2 or ONO), coordination (exchange of ligands between two complex ions), solvate/hydrate.
- Stereo: geometrical (cis and trans, in square planar [MX2L2] and octahedral [MA4B2]; fac and mer in [MA3B3]) and optical (octahedral complexes with didentate ligands, such as [Co(en)3]3+ and cis-[CoCl2(en)2]). Tetrahedral complexes with four different ligands are rare.

### Valence bond theory
- 4 coordination: sp3 tetrahedral (outer, for example [NiCl4]2-, [Ni(CO)4]) or dsp2 square planar ([Ni(CN)4]2-, [Pt(NH3)2Cl2]).
- 6 coordination: sp3d2 outer orbital, high spin ([CoF6]3-, [Fe(H2O)6]3+); d2sp3 inner orbital, low spin ([Co(NH3)6]3+, [Fe(CN)6]3-).
- Magnetic moment = sqrt(n (n + 2)) BM. [Fe(CN)6]3- has 1 unpaired electron; [FeF6]3- has 5.

### Crystal field theory
- Octahedral field splits d orbitals into lower t2g (three) and upper eg (two). The gap is delta o.
- Strong field ligand: delta o is greater than the pairing energy P, so electrons pair and the complex is low spin. Weak field: high spin.
- Tetrahedral splitting is about 4/9 of delta o, always high spin.
- Spectrochemical series (weak to strong): I- < Br- < SCN- < Cl- < F- < OH- < oxalate < H2O < NCS- < EDTA < NH3 < en < bipyridine < phenanthroline < NO2- < CN- < CO
- Colour: the complex absorbs light for a d-d jump and shows the complementary colour. No d electrons, or a full d10, means colourless.
- Metal carbonyls: Ni(CO)4 tetrahedral, Fe(CO)5 trigonal bipyramidal, Cr(CO)6 octahedral. Synergic bonding: ligand gives electrons to the metal and the metal gives electrons back into CO.

### Uses
- Extraction of silver and gold with cyanide complexes. EDTA in water hardness titration. cis-Platin against cancer. Chlorophyll (Mg), haemoglobin (Fe), vitamin B12 (Co). Wilkinson's catalyst for hydrogenation. Electroplating baths.

---

## 6. Haloalkanes and Haloarenes

### Making haloalkanes
- From alcohols: with HCl and ZnCl2 (Lucas reagent), PCl5, PCl3 or thionyl chloride SOCl2 (best, because the by-products SO2 and HCl are gases).
- From alkenes: HX adds by Markovnikov's rule. HBr with peroxide adds the opposite way (anti-Markovnikov, peroxide effect, HBr only).
- Free radical halogenation of alkanes gives mixtures.
- Finkelstein: RCl + NaI in dry acetone gives RI + NaCl (NaCl is insoluble and drives the reaction).
- Swarts: RCl + AgF (or Hg2F2, CoF2, SbF3) gives RF.
- Sandmeyer: ArN2+Cl- with CuCl/HCl or CuBr/HBr gives ArCl or ArBr. Gattermann: the same with copper powder.

### Nucleophilic substitution
- SN2: one step, rate = k [RX] [Nu]. Inversion of configuration (Walden inversion). Order of reactivity: methyl > primary > secondary > tertiary (steric hindrance). Prefers polar aprotic solvents.
- SN1: two steps through a carbocation, rate = k [RX]. Racemisation. Order: tertiary > secondary > primary. Allyl and benzyl halides are fast. Prefers polar protic solvents.
- For the same alkyl group the leaving ability goes R-I > R-Br > R-Cl > R-F.
- Products: aq KOH gives alcohol; NaOR gives ether (Williamson); KCN gives nitrile (R-CN); AgCN gives isonitrile (R-NC); AgNO2 gives nitroalkane; KNO2 gives alkyl nitrite; NH3 gives amine.
- Elimination: alcoholic KOH gives an alkene. Saytzeff's rule: the more substituted alkene is the major product.
- Other: Wurtz reaction 2RX + 2Na in dry ether gives R-R. Grignard reagent RX + Mg in dry ether gives RMgX (needs dry conditions). Wurtz-Fittig makes alkylarenes; Fittig joins two aryl halides.

### Haloarenes
- Less reactive in nucleophilic substitution: the C-X bond has partial double bond character (resonance) and carbon is sp2 (shorter, stronger bond), and the phenyl cation is unstable.
- Nitro groups ortho or para to the halogen make substitution easy. 2,4,6-trinitrochlorobenzene reacts even with water. Dow process: chlorobenzene + NaOH at 623 K and 300 atm gives phenol.
- Halogens are deactivating but ortho and para directing in electrophilic substitution (nitration, sulfonation, Friedel-Crafts).

### Polyhalogen compounds
- CHCl3 (chloroform): once an anaesthetic. Air and light oxidise it to poisonous phosgene COCl2, so keep it in dark bottles filled to the top.
- CHI3 (iodoform): antiseptic. CCl4: fire extinguisher, harms the ozone layer and the liver.
- Freon (CF2Cl2) damages ozone. DDT does not break down in nature and builds up in fat.

### Stereochemistry
- A chiral carbon has four different groups. Enantiomers rotate light in opposite directions. A 50:50 mixture is a racemic mixture and is optically inactive. Retention keeps the arrangement; inversion reverses it.

---

## 7. Alcohols, Phenols and Ethers

### Making alcohols
- Hydration of alkenes (acid, Markovnikov). Hydroboration-oxidation: B2H6 then H2O2 and OH- gives the anti-Markovnikov alcohol.
- Reduction of aldehydes and ketones (NaBH4 or LiAlH4): aldehyde gives primary alcohol, ketone gives secondary alcohol. LiAlH4 also reduces acids and esters to primary alcohols.
- Grignard reagent with HCHO gives a primary alcohol, with other aldehydes a secondary alcohol, with ketones a tertiary alcohol.

### Making phenol
- From cumene: oxidation to cumene hydroperoxide, then acid gives phenol and acetone.
- From chlorobenzene (Dow), from benzene sulphonic acid (fuse with NaOH), from a diazonium salt warmed with water.

### Physical properties and acidity
- Boiling points: alcohols are much higher than hydrocarbons and ethers of similar mass because of hydrogen bonding. Boiling point falls with branching.
- Acidity: alcohols are weaker acids than water (primary > secondary > tertiary). Phenol (pKa about 10) is more acidic than alcohols because the phenoxide ion is stabilised by resonance, so phenol dissolves in NaOH.
- Electron withdrawing groups (such as nitro in ortho and para positions) raise acidity. Electron donating groups (such as methyl) lower it. 2,4,6-Trinitrophenol (picric acid) is as strong as a mineral acid.

### Reactions of alcohols
- With sodium they give hydrogen. With HX, reactivity is tertiary > secondary > primary.
- Lucas test (HCl with ZnCl2): tertiary alcohol is turbid at once, secondary in about 5 minutes, primary stays clear at room temperature.
- Dehydration with conc H2SO4: 443 K gives alkene; 413 K gives ether (primary alcohol).
- Oxidation: primary alcohol gives aldehyde with PCC and carboxylic acid with strong oxidisers (KMnO4, K2Cr2O7). Secondary gives ketone. Tertiary resists oxidation.
- Heated copper at 573 K: primary gives aldehyde, secondary gives ketone, tertiary gives alkene.
- Esterification: alcohol + acid (conc H2SO4) is reversible. Salicylic acid with acetic anhydride gives aspirin.

### Reactions of phenol
- Electrophilic substitution: -OH is activating and ortho, para directing.
- Dilute HNO3 at low temperature gives o- and p-nitrophenol. They are separated by steam distillation, because the ortho form is held by intramolecular hydrogen bonding and is volatile. Conc HNO3 gives picric acid.
- Bromine in CS2 at low temperature gives o- and p-bromophenol. Bromine water gives a white precipitate of 2,4,6-tribromophenol.
- Kolbe's reaction: phenol + NaOH, then CO2, then acid gives salicylic acid.
- Reimer-Tiemann: phenol + CHCl3 + aq NaOH, then acid gives salicylaldehyde.
- Zinc dust distillation gives benzene. Oxidation with chromic acid gives benzoquinone. FeCl3 gives violet colour (test for phenol).

### Ethers
- Williamson synthesis: RONa + R'X (use a primary alkyl halide; tertiary ones eliminate to alkene). Dehydration of alcohols also works.
- Cleavage with HI: R-O-R' gives R-I + R'-OH, and with excess HI both become iodides. With aryl alkyl ethers (anisole) the products are phenol and alkyl iodide. With a tertiary alkyl group the tertiary iodide forms (SN1).
- Anisole is ortho and para directing and takes Friedel-Crafts reactions.
- Ethers have much lower boiling points than isomeric alcohols (no hydrogen bonding between ether molecules).

---

## 8. Aldehydes, Ketones and Carboxylic Acids

### Making aldehydes and ketones
- Oxidation of primary alcohols (aldehyde) and secondary alcohols (ketone). Dehydrogenation with copper at 573 K.
- Hydration of alkynes: ethyne gives ethanal with HgSO4 and H2SO4; other alkynes give ketones.
- Ozonolysis of alkenes. Friedel-Crafts acylation gives aryl ketones.
- Rosenmund: acyl chloride + H2 over Pd on BaSO4 gives aldehyde. Stephen: nitrile + SnCl2/HCl, then water gives aldehyde. DIBAL-H also reduces nitriles and esters to aldehydes.
- Etard: toluene + CrO2Cl2 then H3O+ gives benzaldehyde. Gattermann-Koch: benzene + CO + HCl with AlCl3 and CuCl gives benzaldehyde.

### Nucleophilic addition
- The carbonyl carbon is attacked by nucleophiles. Aldehydes are more reactive than ketones (less steric crowding, and only one electron donating alkyl group). Aromatic carbonyls are less reactive (resonance).
- HCN gives cyanohydrin. NaHSO3 gives the bisulphite addition product. Alcohol with dry HCl gives hemiacetal then acetal.
- Ammonia derivatives (H2N-Z): hydroxylamine gives oxime, hydrazine gives hydrazone, phenylhydrazine gives phenylhydrazone, semicarbazide gives semicarbazone, 2,4-DNP gives an orange-yellow precipitate (the test for a carbonyl group).

### Other reactions
- Reduction: NaBH4 or LiAlH4 gives alcohol. Clemmensen (Zn-Hg and conc HCl) and Wolff-Kishner (NH2NH2 then KOH in ethylene glycol, heat) turn C=O into CH2.
- Oxidation: aldehydes are easily oxidised. Tollens' reagent gives a silver mirror. Fehling's solution gives a red-brown precipitate of Cu2O (aliphatic aldehydes only, not aromatic ones). Ketones do not react with these, they need strong oxidisers and then break the carbon chain.
- Haloform (iodoform) reaction: methyl ketones, ethanal and CH3CH(OH)-R with NaOH and I2 give yellow CHI3 and the carboxylate with one carbon less.
- Aldol condensation: aldehydes and ketones with alpha hydrogen, in dilute NaOH, give a beta-hydroxy aldehyde or ketone (aldol), which loses water on heating to give an alpha,beta-unsaturated compound. Cross aldol uses two different carbonyl compounds.
- Cannizzaro: aldehydes with no alpha hydrogen (HCHO, benzaldehyde) in conc NaOH give one alcohol and one carboxylate (disproportionation).
- Benzaldehyde in electrophilic substitution: the ring is deactivated and meta directing.

### Carboxylic acids: making
- Oxidation of primary alcohols or aldehydes. Alkylbenzene with KMnO4 gives benzoic acid. Hydrolysis of nitriles, amides or esters. Grignard reagent + CO2, then acid. Hydrolysis of acyl chlorides and anhydrides.

### Carboxylic acids: properties and reactions
- Dimers from hydrogen bonding, so high boiling points. Small acids dissolve in water.
- Acidity: stronger than phenol and alcohols. Electron withdrawing groups raise it (FCH2COOH > ClCH2COOH > BrCH2COOH > CH3COOH) and electron donating groups lower it. Benzoic acid (pKa 4.2) is stronger than ethanoic acid (4.76). Methanoic acid (3.75) is the strongest simple acid.
- Reactions: fizzing with NaHCO3 (CO2) is the test for acid. Esterification. With PCl5 or SOCl2 acyl chloride. With NH3 gives ammonium salt, and heat gives amide.
- LiAlH4 or B2H6 reduces the acid to a primary alcohol.
- Hell-Volhard-Zelinsky: X2 with red phosphorus gives the alpha-halo acid.
- Decarboxylation: sodium salt heated with soda lime (NaOH + CaO) gives an alkane with one carbon less. Kolbe electrolysis of the sodium salt gives R-R at the anode.
- Benzoic acid is meta directing and does not take Friedel-Crafts reactions.

---

## 9. Amines

### Classes
- Primary (R-NH2), secondary (R2NH), tertiary (R3N). Aryl amines have nitrogen on the ring.

### Making amines
- Reduction of nitro compounds with Sn/HCl, Fe/HCl (preferred industrially) or H2 over Pd.
- Ammonolysis of alkyl halides gives a mixture of primary, secondary, tertiary amines and quaternary salt; large excess of ammonia favours the primary amine.
- Reduction of nitriles (LiAlH4 or H2/Ni) gives a primary amine with one more carbon. Reduction of amides with LiAlH4.
- Gabriel phthalimide synthesis: phthalimide + KOH, then R-X, then hydrolysis with NaOH gives a pure primary aliphatic amine only (aryl halides do not take part).
- Hoffmann bromamide degradation: RCONH2 + Br2 + 4NaOH gives RNH2 + Na2CO3 + 2NaBr + 2H2O. The amine has one carbon less than the amide.

### Properties
- Boiling points: primary > secondary > tertiary (hydrogen bonding), and all above alkanes but below alcohols.
- Basic strength in water: for the ethyl series (C2H5)2NH > (C2H5)3N > C2H5NH2 > NH3. For the methyl series (CH3)2NH > CH3NH2 > (CH3)3N > NH3. This comes from inductive effect, solvation and steric hindrance.
- Aromatic amines are weaker bases than ammonia because the lone pair joins the ring (resonance). Electron donating groups on the ring raise basicity, withdrawing groups lower it.

### Reactions
- Carbylamine test: a primary amine (aliphatic or aromatic) + CHCl3 + alcoholic KOH gives a foul smelling isocyanide.
- Acylation: with acid chloride or anhydride (base like pyridine) gives an amide.
- Hinsberg's reagent (benzenesulphonyl chloride): primary amine gives a product soluble in alkali, secondary gives an insoluble one, tertiary does not react.
- Nitrous acid (NaNO2 + HCl): aliphatic primary amine gives an alcohol and nitrogen gas. Aromatic primary amine at 273-278 K gives a diazonium salt. Secondary amines give yellow oily nitrosamines.
- Aniline with bromine water gives a white precipitate of 2,4,6-tribromoaniline. To get the mono product, protect -NH2 by acetylation first, then brominate, then hydrolyse.
- Nitration of aniline in acid gives a lot of the meta product (anilinium ion). To avoid it, acetylate first.
- Aniline does not take Friedel-Crafts reactions (it makes a salt with AlCl3). Sulfonation gives sulfanilic acid (a zwitterion).

### Diazonium salts
- Made by diazotisation: ArNH2 + NaNO2 + HCl at 273-278 K gives ArN2+Cl-. Unstable above 5 deg C.
- Replacement: CuCl/HCl or CuBr/HBr (Sandmeyer) give ArCl, ArBr; CuCN/KCN gives ArCN; Cu powder with HX (Gattermann); KI gives ArI; HBF4 then heat gives ArF (Balz-Schiemann); warm water gives phenol; H3PO2 or ethanol gives the arene (removes the amino group).
- Coupling: with phenol (alkaline, pH 9-10) gives p-hydroxyazobenzene (orange dye). With aniline (pH 4-5) gives p-aminoazobenzene (yellow dye). Azo dyes are used for colouring.

---

## 10. Biomolecules

### Carbohydrates
- Monosaccharides: glucose, fructose, galactose. Disaccharides: sucrose, maltose, lactose. Polysaccharides: starch, cellulose, glycogen.
- Sucrose = glucose + fructose, joined by an alpha-1,2 glycosidic link. It is a non-reducing sugar. Hydrolysis gives invert sugar (a mixture of glucose +52.5 and fructose -92.4, so the rotation changes from + to -).
- Maltose = two glucose (alpha-1,4). Lactose = galactose + glucose (beta-1,4). Both are reducing sugars.
- Starch: amylose (15-20%, linear alpha-1,4, soluble) and amylopectin (80-85%, branched with alpha-1,4 and alpha-1,6, insoluble). Cellulose: beta-glucose chain, beta-1,4, humans cannot digest it. Glycogen is animal starch, highly branched.
- Glucose evidence: HI gives n-hexane (straight 6 carbon chain); HCN gives a cyanohydrin and hydroxylamine an oxime (C=O group); bromine water gives gluconic acid (aldehyde); nitric acid gives saccharic acid; acetic anhydride gives a pentaacetate (five -OH).
- It does not give Schiff's test or the NaHSO3 addition, and the pentaacetate does not react with hydroxylamine, so the ring (pyranose) form exists. The alpha and beta forms are anomers (they differ at C-1). Mutarotation: alpha (+111) and beta (+19.2) settle at +52.5.
- D and L notation is linked to glyceraldehyde. Natural glucose is D, and it is dextrorotatory. Fructose is laevorotatory and forms a furanose ring.

### Proteins and amino acids
- Amino acid: H2N-CHR-COOH. Natural proteins have alpha amino acids. In water they exist as a zwitterion. At the isoelectric point the net charge is zero and solubility is least.
- Essential amino acids cannot be made in the body (valine, leucine, isoleucine, lysine, methionine, phenylalanine, threonine, tryptophan, histidine, arginine). The others are non-essential.
- Peptide bond: -CO-NH- formed between amino acids.
- Structure: primary (order of amino acids), secondary (alpha helix and beta pleated sheet, held by hydrogen bonds), tertiary (folding by hydrogen bonds, disulphide bridges, ionic and van der Waals forces), quaternary (several chains, for example haemoglobin).
- Fibrous proteins (keratin, myosin) are insoluble. Globular proteins (insulin, albumin) are soluble.
- Denaturation (heat, acid, heavy metals) destroys the secondary and tertiary structure but not the primary. Examples: boiled egg, curdled milk.
- Enzymes are protein biocatalysts and are very specific.

### Vitamins
- Fat soluble (stored in the body): A, D, E, K. Water soluble (needed daily): B group and C.
- A: night blindness, xerophthalmia. B1: beri-beri. B2: cracks at the lips. B6: convulsions. B12: pernicious anaemia. C: scurvy. D: rickets in children and osteomalacia in adults. E: weak red cells and muscles. K: slow blood clotting.

### Nucleic acids
- Nucleoside = sugar + base. Nucleotide = sugar + base + phosphate. Linked by phosphodiester bonds.
- DNA: 2-deoxyribose; bases A, G, C, T; double helix. A pairs with T by 2 hydrogen bonds and G with C by 3.
- RNA: ribose; bases A, G, C, U; single strand. Types: mRNA, rRNA, tRNA.
- DNA stores genetic information and replicates. RNA helps make proteins. DNA fingerprinting uses its pattern to identify people.

---

## 11. The p-block elements

### Group 15
- N2 is unreactive because of its very strong triple bond (941 kJ/mol).
- Haber process: N2 + 3H2 gives 2NH3, with iron catalyst (Mo promoter), 200 atm, about 700 K. NH3 is pyramidal and basic. Nessler's reagent turns brown with ammonia.
- Ostwald process: 4NH3 + 5O2 gives 4NO + 6H2O (Pt/Rh gauze, 500 K, 9 bar). Then 2NO + O2 gives 2NO2, and 3NO2 + H2O gives 2HNO3 + NO.
- Brown ring test for nitrate: FeSO4 and conc H2SO4 down the side form [Fe(H2O)5(NO)]2+.
- White phosphorus (P4 tetrahedral, reactive, glows, kept under water, poisonous). Red phosphorus is polymeric and less reactive.
- PH3 from Ca3P2 + 6H2O. PCl5 is trigonal bipyramidal. In solid state it is [PCl4]+[PCl6]-.
- Oxoacids: H3PO2 (hypophosphorous, monobasic, reducing), H3PO3 (dibasic), H3PO4 (tribasic).

### Group 16
- Ozone O3: made by a silent electric discharge through oxygen. It is a strong oxidiser and protects us from UV light.
- SO2 is a reducing, bleaching gas and causes acid rain.
- Contact process for H2SO4: 2SO2 + O2 gives 2SO3 (V2O5, 2 bar, 720 K). SO3 is absorbed in H2SO4 to make oleum (H2S2O7), then diluted. H2SO4 is dibasic, dehydrating and oxidising.

### Group 17
- Fluorine is the most electronegative and strongest oxidiser (F2 oxidises water).
- Cl2: MnO2 + 4HCl gives MnCl2 + Cl2 + 2H2O. Deacon process: 4HCl + O2 over CuCl2 at 723 K gives 2Cl2 + 2H2O. Also from electrolysis of brine. Chlorine bleaches by oxidation, and only in the presence of moisture.
- Interhalogens (ClF, ClF3, BrF5, IF7) are more reactive than the halogens (except fluorine). IF7 is pentagonal bipyramidal.

### Group 18
- Noble gases are inert (full shells). Xenon forms compounds: Xe + F2 gives XeF2 (673 K, Xe in excess), XeF4 (873 K, 1:5 ratio) and XeF6 (573 K, 60-70 bar, 1:20).
- Shapes: XeF2 linear, XeF4 square planar, XeF6 distorted octahedral, XeO3 pyramidal, XeOF4 square pyramidal.
- Hydrolysis: XeF6 + 3H2O gives XeO3 + 6HF. 6XeF4 + 12H2O gives 4Xe + 2XeO3 + 24HF + 3O2.

---

## Quick formula sheet

- Molarity = moles / litres; molality = moles / kg
- dTb = i Kb m; dTf = i Kf m; Pi = i C R T
- E = E0 - (0.059 / n) log Q; Delta G0 = - n F E0
- Lambda m = kappa x 1000 / M; alpha = Lambda m / Lambda m0
- Zero order: [A] = [A]0 - k t; t1/2 = [A]0 / 2k
- First order: k = (2.303 / t) log([A]0 / [A]); t1/2 = 0.693 / k
- log (k2 / k1) = (Ea / 2.303 R) x (1/T1 - 1/T2)
- Spin only magnetic moment = sqrt(n (n + 2)) BM

## Good luck!

Revise a little every day. Name reactions and tests are worth the most marks, so practise writing them out.
