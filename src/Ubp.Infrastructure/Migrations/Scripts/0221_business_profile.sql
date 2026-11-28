-- 0221 — نشاط الشركة (business profile)
-- يحدد الموديولات المتاحة في النسخة: «clinic» (الافتراضي، السلوك الحالي كما هو)
-- أو «coffee» (مصنع ومحل بن: تُخفى وتُمنع شاشات الحجز والخدمات المحجوزة والتسويات).
ALTER TABLE app_settings
    ADD COLUMN IF NOT EXISTS business_profile text NOT NULL DEFAULT 'clinic';

DO $$
BEGIN
    IF NOT EXISTS (SELECT 1 FROM pg_constraint WHERE conname = 'ck_app_settings_business_profile') THEN
        ALTER TABLE app_settings ADD CONSTRAINT ck_app_settings_business_profile
            CHECK (business_profile IN ('clinic', 'coffee'));
    END IF;
END $$;

COMMENT ON COLUMN app_settings.business_profile IS
    'نشاط الشركة: clinic (الافتراضي) أو coffee؛ يحدد الشاشات المتاحة على السيرفر — 0221';
