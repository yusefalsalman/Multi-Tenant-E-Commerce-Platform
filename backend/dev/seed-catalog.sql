DO $seed$
DECLARE
    item record;
    store_id integer;
    new_product_id integer;
    new_variant_id integer;
BEGIN
    FOR item IN
        SELECT * FROM (VALUES
            ('coffee-shop', 'Dark Roast', 120.00, 10),
            ('tea-shop', 'Green Tea', 90.00, 6)
        ) AS seed(store_slug, product_name, unit_price, starting_stock)
    LOOP
        SELECT tenant_id INTO STRICT store_id
        FROM tenants
        WHERE slug = item.store_slug AND is_active;

        IF EXISTS (
            SELECT 1 FROM product_variants
            WHERE tenant_id = store_id AND sku = 'BAG-250G'
        ) THEN
            CONTINUE;
        END IF;

        INSERT INTO products (tenant_id, name)
        VALUES (store_id, item.product_name)
        RETURNING product_id INTO new_product_id;

        INSERT INTO product_variants
            (tenant_id, product_id, name, sku, unit_price)
        VALUES
            (store_id, new_product_id, '250 g bag', 'BAG-250G', item.unit_price)
        RETURNING product_variant_id INTO new_variant_id;

        INSERT INTO inventory
            (product_variant_id, tenant_id, quantity_on_hand, quantity_reserved, created_at)
        VALUES
            (new_variant_id, store_id, item.starting_stock, 0, CURRENT_TIMESTAMP);
    END LOOP;
END;
$seed$;
