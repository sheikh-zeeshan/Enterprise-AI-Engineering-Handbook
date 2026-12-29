SELECT TOP (2) av.Id, sv.Id, price.Id, service.Name, sv.DurationMinutes, sv.RequiredBayType,
       sv.QualificationCode, price.Currency, price.UnitPrice, price.TaxRate
FROM customer.CustomerAccount account WITH (HOLDLOCK)
JOIN customer.AccountVehicle av WITH (HOLDLOCK) ON av.CustomerAccountId=account.Id
JOIN customer.Vehicle v WITH (HOLDLOCK) ON av.VehicleId=v.Id
JOIN catalog.VehicleType vt WITH (HOLDLOCK) ON vt.Id=v.VehicleTypeId
JOIN station.StationVehicleType eligible WITH (HOLDLOCK)
    ON eligible.StationId=@station AND eligible.VehicleTypeId=vt.Id
JOIN station.StationService ss WITH (HOLDLOCK) ON ss.StationId=@station AND ss.ServiceId=@service
JOIN catalog.Service service WITH (HOLDLOCK) ON service.Id=ss.ServiceId
JOIN catalog.ServiceVersion sv WITH (HOLDLOCK) ON sv.ServiceId=service.Id
JOIN catalog.PriceVersion price WITH (HOLDLOCK) ON price.ServiceVersionId=sv.Id
    AND price.VehicleTypeId=vt.Id AND price.Currency=account.BillingCurrency
WHERE account.Id=@account AND v.Id=@vehicle
    AND av.IsActive=1 AND v.IsActive=1 AND vt.IsActive=1 AND ss.IsActive=1
    AND service.IsActive=1 AND sv.IsActive=1 AND price.IsActive=1
    AND av.ValidFrom<=@day AND (av.ValidTo IS NULL OR @day<av.ValidTo)
    AND ss.ValidFrom<=@day AND (ss.ValidTo IS NULL OR @day<ss.ValidTo)
    AND sv.ValidFrom<=@day AND (sv.ValidTo IS NULL OR @day<sv.ValidTo)
    AND price.ValidFrom<=@day AND (price.ValidTo IS NULL OR @day<price.ValidTo);
