# Word list sources

The three files in this folder are embedded into `Application.dll` and read by
`WordDictionaryService`.

| File             | Words |
|------------------|-------|
| `nouns.txt`      | 4000  |
| `verbs.txt`      | 1093  |
| `adjectives.txt` | 1100  |

Format: lowercase, letters `a-z` only, one word per line, sorted, no duplicates.
A word can be in more than one file (for example `design` is a noun and a verb).

## Sources and licenses

| Source | Used for | License |
|--------|----------|---------|
| [wordfreq](https://github.com/rspeer/wordfreq) 3.1.1 (`top_n_list("en", 60000)`) | List of common English words, ranked by frequency | Code: Apache-2.0. Data: CC BY-SA 4.0 |
| [WordNet](https://wordnet.princeton.edu/) 3.0 (through NLTK 3.9.2) | Part of speech of each word and how often each sense is used (SemCor tag counts) | WordNet 3.0 license (free to use, copy and change, with copyright notice) |
| [List of Dirty, Naughty, Obscene, and Otherwise Bad Words](https://github.com/LDNOOBW/List-of-Dirty-Naughty-Obscene-and-Otherwise-Bad-Words) (`en`) | Filter only: words to skip | CC BY 4.0 |
| NLTK stopwords corpus | Filter only: skip function words like `the`, `and` | Distributed with NLTK data |
| NLTK names corpus (Mark Kantrowitz, 1991) | Filter only: skip words that are mostly first names | Free to use with credit |

Only the first two sources give words to the lists. The last three are used only
to remove words. No words from them are stored here.

The word choice is based on wordfreq's frequency ranking (CC BY-SA 4.0 data).
The files keep only plain English words, not the frequency numbers.

WordNet copyright notice: WordNet 3.0 Copyright 2006 by Princeton University.
All rights reserved.

## How the lists were built

A one-off Python script (not kept in the repo) went through the 60 000 most common
English words from wordfreq, from most common to less common, and kept a word when
all of these were true:

1. Only letters `a-z`, 3 to 14 letters long.
2. Not a stopword, not a number word (`five`, `first`), not on a bad-word list
   (LDNOOBW plus a hand-made list of sexual, violent, drug, slur and insult words).
   Simple forms of a bad word (`-s`, `-ed`, `-ing`, `-er`, `-y`) are also skipped.
3. The word itself is a WordNet lemma (base form) for the part of speech.
   Plurals (`glasses`), verb forms (`running`, `found`) and comparatives
   (`bigger`, `best`) are skipped.
4. The part of speech is the main use of the word: it has the highest WordNet tag
   count, or at least 40% of all counts. Adverb counts are included, so words like
   `well` do not become adjectives. If a word has no counts, it is kept only when
   WordNet knows it as one part of speech.
5. Gerunds as nouns (`waiting`) need a noun count of at least 3.
   Participles as adjectives (`missed`, `announced`) need an adjective count of at
   least 7 and at least 70% of all counts.
6. Senses that are only names of places or people are ignored. Words that are
   mostly a proper name (`henry`, `soviet`) or a first name (`anna`) are skipped.

The script stopped when it had 4000 nouns, 1100 verbs and 1100 adjectives
before the hand review.
Then all three lists were read by eye. About 250 more words were removed by hand:
odd words, names, dark or sensitive topics (crime, disease, weapons, sex, extreme politics)
and words that are not really that part of speech.
