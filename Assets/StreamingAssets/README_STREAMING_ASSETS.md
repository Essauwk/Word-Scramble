## StreamingAssets layout (stable for builds)

هدفنا: **أي تغيير بعد الـ Build = استبدال ملف في نفس المسار بنفس الاسم**.

### Audio
- `Audio/phase1.mp3`  
  - يشتغل أول ما Phase 1 تبدأ
- `Audio/phase2.mp3`  
  - يشتغل أول ما Phase 2 تبدأ

### Video (3 slots)
- Phase 1:
  - `Video/Phase1/slot1.mp4`
  - `Video/Phase1/slot2.mp4`
  - `Video/Phase1/slot3.mp4`
- Phase 2:
  - `Video/Phase2/slot1.mp4`
  - `Video/Phase2/slot2.mp4`
  - `Video/Phase2/slot3.mp4`

### How to update media after a build
1) خُد الملفات الجديدة.
2) استبدل الملفات الموجودة **بنفس الاسم** داخل نفس الفولدر.
3) شغّل البرنامج تاني — مفيش أي تغييرات كود مطلوبة.

