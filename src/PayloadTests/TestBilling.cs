using NUnit.Framework;
using NUnit.Framework.Legacy;
using System;

namespace Payload.Tests
{
    public class TestBilling
    {
        dynamic billing_schedule;
        dynamic customer_account;
        dynamic processing_account;

        [SetUp]
        public void Setup()
        {
            PayloadTestSetup.initAPI();
            this.processing_account = Fixtures.processing_account();
            this.customer_account = Fixtures.customer_account();

            this.billing_schedule = pl.BillingSchedule.Create(new
            {
                start_date = "2026-01-01",
                end_date = "2026-12-31",
                recurring_frequency = "monthly",
                type = "subscription",
                customer_id = this.customer_account.id,
                processing_id = this.processing_account.id,
                charges = new[] { new pl.BillingCharge(new { type = "option_1", amount = 39.99 }) }
            });
        }

        [Test]
        public void test_create_billing_schedule()
        {
            ClassicAssert.AreEqual(typeof(pl.BillingSchedule), this.billing_schedule.GetType());
            ClassicAssert.True(this.billing_schedule.processing_id == this.processing_account.id);
            ClassicAssert.True(this.billing_schedule.charges[0].amount == 39.99);
        }

        [Test]
        public void test_update_billing_schedule_frequency()
        {
            ClassicAssert.True(this.billing_schedule.processing_id == processing_account.id);
            ClassicAssert.True(this.billing_schedule.charges[0].amount == 39.99);

            this.billing_schedule.Update(new { recurring_frequency = "quarterly" });

            ClassicAssert.True(this.billing_schedule.recurring_frequency == "quarterly");
        }


        [Test]
        public void test_select_billing_charge()
        {
            var billing_charge = pl.BillingSchedule.Select("*", "charges").Get(this.billing_schedule.id).charges[0];

            ClassicAssert.AreEqual(typeof(pl.BillingCharge), billing_charge.GetType());
        }


        [Test]
        public void test_billing_schedule_one()
        {
            ClassicAssert.NotNull(pl.BillingSchedule.FilterBy(new { type = this.billing_schedule.type }).One());
            ClassicAssert.AreEqual(typeof(pl.BillingSchedule), pl.BillingSchedule.FilterBy(new { type = billing_schedule.type }).One().GetType());
        }

        [Test]
        public void test_billing_charge_one()
        {
            ClassicAssert.NotNull(pl.BillingCharge.FilterBy(new { type = this.billing_schedule.charges[0].type }).One());

            ClassicAssert.AreEqual(typeof(pl.BillingCharge), pl.BillingCharge.FilterBy(new { type = this.billing_schedule.charges[0].type }).One().GetType());
        }
    }
}





