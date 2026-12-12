"""Shrinks a PDF made by apply.py/roadmap.py: subsets the embedded fonts and rewrites the file (~340 MB -> ~10 MB).
usage: compress.py IN.pdf OUT.pdf"""
import sys
import pymupdf

doc = pymupdf.open(sys.argv[1])
doc.subset_fonts()
doc.save(sys.argv[2], garbage=4, deflate=True, use_objstms=1)
print(sys.argv[2])
